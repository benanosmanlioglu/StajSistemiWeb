using GorselIslemeApi.Goruntu;
using GorselIslemeApi.Modeller;
using GorselIslemeApi.Ortak;
using GorselIslemeApi.Servisler;
using OpenCvSharp;

namespace GorselIslemeApi.Okuyucular
{
    // JPG/PNG ve taranmış (metinsiz) PDF sayfaları:
    //  1) Görüntü kalibre edilir (ölçek + tablo çizgilerinden eğiklik), tablolar bulunur
    //  2) Her değer hücresi şablondaki adresinden bulunur (etiket okunmaz). Yazı olan hücrelerin
    //     kesitleri numaralanıp tek görüntüde birleştirilir ve OCR.space'e TEK istekle gönderilir
    //  3) Cevap numaralara göre alanlara eşlenir; numarası gelmeyen ya da biçimine uymayan alan "okunamadı" olur.
    //     Komşu hücreye taşmış e-posta / telefon kendi alanına alınır (TasanMetinAyiklayici)
    //  4) Kutular ve kaşe mürekkep oranıyla belirlenir (OpenCvSharp)
    public class OcrBelgeOkuyucu : IBelgeOkuyucu
    {
        private readonly OcrSpaceIstemcisi _ocr;
        private readonly GoruntuAnalizcisi _analizci;
        private readonly ILogger<OcrBelgeOkuyucu> _gunluk;

        public OcrBelgeOkuyucu(OcrSpaceIstemcisi ocr, GoruntuAnalizcisi analizci, ILogger<OcrBelgeOkuyucu> gunluk)
        {
            _ocr = ocr;
            _analizci = analizci;
            _gunluk = gunluk;
        }

        public IReadOnlyCollection<string> Uzantilar => new[] { ".jpg", ".jpeg", ".png" };

        public async Task<AnalizSonucu> OkuAsync(byte[] icerik, CancellationToken iptal)
        {
            using var goruntu = Cv2.ImDecode(icerik, ImreadModes.Color);
            if (goruntu.Empty())
            {
                var sonuc = new AnalizSonucu { BelgeOkunabildi = false, Kaynak = "ocr" };
                sonuc.Hatalar.Add("Görüntü dosyası açılamadı, dosya bozuk olabilir.");
                return sonuc;
            }
            return await GoruntuyuOkuAsync(goruntu, iptal);
        }

        public async Task<AnalizSonucu> GoruntuyuOkuAsync(Mat goruntu, CancellationToken iptal)
        {
            var esik = _analizci.Esikler;
            var sablon = _analizci.Sablon;
            using var olcekli = SayfaKalibrasyonu.GriyeCevirVeOlcekle(goruntu, esik, out _);
            using var duz = SayfaKalibrasyonu.EgiklikDuzelt(olcekli, esik, out double aci);
            if (aci != 0) _gunluk.LogInformation("Sayfa eğikliği {Aci:F2}° düzeltildi", aci);

            var sonuc = new AnalizSonucu { Kaynak = "ocr" };
            var tablolar = _analizci.TablolariHazirla(duz, sonuc);
            if (tablolar == null) return sonuc;

            // 1) Değer hücreleri: adres şablondan; mürekkep yoksa hücre boştur ve OCR'a gönderilmez
            using var murekkep = SayfaKalibrasyonu.MurekkepMaskesi(duz, esik);
            var gonderilecekler = new List<(int No, Rect Hucre)>();
            var numaraliAlanlar = new Dictionary<int, SablonAlani>();
            for (int t = 0; t < sablon.Tablolar.Count; t++)
            {
                foreach (var alan in sablon.Tablolar[t].Alanlar.Where(a => a.Tur == "Metin"))
                {
                    var hucre = GoruntuAnalizcisi.HucreBul(tablolar, t, alan.Satir, alan.Sutun);
                    if (hucre == null)
                    {
                        sonuc.OkunamayanAlanlar.Add(alan.Anahtar);
                        continue;
                    }

                    double oran = MurekkepAnalizi.Oran(murekkep, SayfaKalibrasyonu.Daralt(hucre.Value, esik.HucreKenarPayiPx));
                    if (oran < esik.DoluAlanMurekkepEsigi)
                    {
                        sonuc.BosAlanlar.Add(alan.Anahtar);
                        continue;
                    }

                    int no = gonderilecekler.Count + 1;
                    gonderilecekler.Add((no, hucre.Value));
                    numaraliAlanlar[no] = alan;
                }
            }

            // 2) Tek OCR isteği: numaralı kesitler alt alta, kelime kutusu (overlay) istenmez
            if (gonderilecekler.Count > 0)
            {
                Dictionary<int, string> metinler;
                try
                {
                    using var birlesik = KesitBirlestirici.Birlestir(duz, gonderilecekler, esik);
                    var ocrSonucu = await _ocr.OkuAsync(birlesik, kelimeKutulari: false, iptal);
                    _gunluk.LogInformation("Kesit OCR: {Adet} kesit, {Boyut} görüntü, önbellekten: {Onbellek}",
                                           gonderilecekler.Count, $"{birlesik.Width}x{birlesik.Height}", ocrSonucu.OnbellektenMi);
                    metinler = NumaraliMetinCozucu.Coz(ocrSonucu.Metin, numaraliAlanlar.Keys.ToHashSet());
                }
                catch (OcrHatasi ex)
                {
                    // OCR başarısızsa bütün metin alanları "okunamadı" olur (web sitesinde: elle kontrol gerekli)
                    sonuc.Hatalar.Add(ex.Message);
                    sonuc.BosAlanlar.Clear();
                    foreach (var alan in sablon.Tablolar.SelectMany(t => t.Alanlar).Where(a => a.Tur == "Metin"))
                        if (!sonuc.OkunamayanAlanlar.Contains(alan.Anahtar)) sonuc.OkunamayanAlanlar.Add(alan.Anahtar);
                    metinler = new Dictionary<int, string>();
                    numaraliAlanlar.Clear();
                }

                // 3) Numaraya göre eşleme
                var hamlar = numaraliAlanlar.ToDictionary(
                    x => x.Value.Anahtar, x => metinler.TryGetValue(x.Key, out var m) ? BicimDenetimi.Sadelestir(m) : string.Empty);
                var denetlenecekler = numaraliAlanlar.Values.ToList();

                // 3a) Komşu hücreye taşan e-posta / telefon kendi alanına alınır (alan boş ya da okunamadıysa)
                var ogrenciTablosu = sablon.Tablolar.FirstOrDefault(t => t.Alanlar.Any(a => a.Anahtar == TasanMetinAyiklayici.HedefAnahtar));
                if (ogrenciTablosu != null)
                {
                    var kaynaklar = TasanMetinAyiklayici.Ayikla(hamlar, ogrenciTablosu.Alanlar);
                    if (kaynaklar.Count > 0)
                    {
                        string hedef = TasanMetinAyiklayici.HedefAnahtar;
                        sonuc.KomsuHucredenAlinanlar[hedef] = kaynaklar;
                        sonuc.BosAlanlar.Remove(hedef);
                        sonuc.OkunamayanAlanlar.Remove(hedef);
                        if (denetlenecekler.All(a => a.Anahtar != hedef))
                            denetlenecekler.Add(ogrenciTablosu.Alanlar.First(a => a.Anahtar == hedef));
                        _gunluk.LogInformation("Taşan e-posta / telefon {Kaynaklar} hücresinden alındı", string.Join(", ", kaynaklar));
                    }
                }

                // 3b) Biçim denetimi (güven kuralı)
                foreach (var alan in denetlenecekler)
                {
                    string ham = hamlar[alan.Anahtar];
                    string? deger = ham.Length == 0 ? null : BicimDenetimi.Denetle(alan.Bicim, ham);
                    if (deger != null)
                    {
                        sonuc.OkunanAlanlar[alan.Anahtar] = deger;
                        continue;
                    }

                    sonuc.OkunamayanAlanlar.Add(alan.Anahtar);
                    if (ham.Length > 0) sonuc.BicimeUymayanlar[alan.Anahtar] = ham;
                }
            }

            // 4) Kutular, kaşe ve onaylar (mürekkep oranı; eşikler sablon.json'da). Kelime kutusu istenmediği için
            //    onay kısımlarındaki basılı şablon yazısı ayrılamaz; onaylarda yalnızca doldurma yerlerine bakılır.
            _analizci.KutuVeOnaylariOku(duz, tablolar, new List<SayfaKelimesi>(), sonuc, kelimeKutulariVar: false);
            return sonuc;
        }
    }
}
