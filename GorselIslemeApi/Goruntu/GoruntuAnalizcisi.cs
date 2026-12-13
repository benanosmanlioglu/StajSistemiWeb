using GorselIslemeApi.Modeller;
using GorselIslemeApi.Ortak;
using Microsoft.Extensions.Options;
using OpenCvSharp;

namespace GorselIslemeApi.Goruntu
{
    // Sayfa üzerindeki bir kelime ve kutusu (piksel, kalibre edilmiş sayfa koordinatında)
    public class SayfaKelimesi
    {
        public string Metin { get; set; } = string.Empty;
        public Rect Bolge { get; set; }
    }

    // Kalibre edilmiş sayfa görüntüsü + kelimeler (OCR'dan ya da metinli PDF'ten) → analiz sonucu.
    // PdfBelgeOkuyucu ve OcrBelgeOkuyucu ortak olarak bunu kullanır.
    public class GoruntuAnalizcisi
    {
        private readonly SablonAyarlari _sablon;

        public GoruntuAnalizcisi(IOptions<SablonAyarlari> sablon)
        {
            _sablon = sablon.Value;
        }

        public GoruntuEsikleri Esikler => _sablon.Goruntu;

        public SablonAyarlari Sablon => _sablon;

        // Metinli PDF yolu: kelimeler PDF'ten gelir, değerler etiket-değer eşleştirmesiyle alınır
        public AnalizSonucu Analiz(Mat gri, List<SayfaKelimesi> kelimeler, string kaynak)
        {
            var esik = _sablon.Goruntu;
            var sonuc = new AnalizSonucu { Kaynak = kaynak };

            var tablolar = TablolariHazirla(gri, sonuc);
            if (tablolar == null) return sonuc;

            using var murekkep = SayfaKalibrasyonu.MurekkepMaskesi(gri, esik);

            // 1) Hücre metinleri: merkezi hücrenin içinde kalan kelimeler, satır satır soldan sağa
            var okunanTablolar = tablolar.Select(t => new OkunanTablo
            {
                Satirlar = t.Satirlar.Select(satir => satir.Select(hucre => new OkunanHucre
                {
                    Bolge = hucre,
                    Metin = HucreMetni(hucre, kelimeler, esik.SatirToleransPx)
                }).ToList()).ToList()
            }).ToList();

            // Metni olmayan değer hücresinde mürekkep varsa yazı vardır ama okunamamıştır
            EtiketEslestirici.AlanlariCikar(okunanTablolar, _sablon, sonuc, hucre =>
                MurekkepAnalizi.Oran(murekkep, SayfaKalibrasyonu.Daralt(hucre.Bolge!.Value, esik.HucreKenarPayiPx))
                    < esik.DoluAlanMurekkepEsigi);

            KutuVeOnaylariOku(gri, tablolar, kelimeler, sonuc);
            return sonuc;
        }

        // Tabloları bulur, birleşik görünenleri şablona göre böler, sayıları denetler.
        // Tablolar eksikse bütün alanlar "okunamadı" yazılır ve null döner.
        public List<TespitEdilenTablo>? TablolariHazirla(Mat gri, AnalizSonucu sonuc)
        {
            var bulunanlar = SayfaKalibrasyonu.TablolariBul(gri, _sablon.Goruntu);
            foreach (var t in bulunanlar) TekHucreliSatirlariAt(t);
            var tablolar = SablonaGoreBol(bulunanlar);
            if (tablolar.Count < _sablon.Tablolar.Count)
            {
                sonuc.Hatalar.Add($"Sayfada resmi Ek-16'daki {_sablon.Tablolar.Count} tablo bulunamadı ({tablolar.Count} tablo bulundu). Belge düz ve tam sayfa taranmalıdır.");
                foreach (var alan in _sablon.Tablolar.SelectMany(t => t.Alanlar)) sonuc.OkunamayanAlanlar.Add(alan.Anahtar);
                sonuc.OkunamayanAlanlar.AddRange(new[] { "KaseImza", "OgrenciOnayi", "DanismanOnayi" });
                return null;
            }

            // Şablondaki satır sayısıyla uyuşmayan tablo kalibrasyonun bozuk olduğunu gösterir
            for (int t = 0; t < _sablon.Tablolar.Count; t++)
            {
                if (tablolar[t].Satirlar.Count != _sablon.Tablolar[t].SatirSayisi)
                    sonuc.Hatalar.Add($"\"{_sablon.Tablolar[t].Ad}\" tablosunda {_sablon.Tablolar[t].SatirSayisi} satır bekleniyordu, {tablolar[t].Satirlar.Count} satır bulundu.");
            }
            return tablolar;
        }

        // Tablo başlığının ("İŞVEREN VEYA YETKİLİNİN") alt çizgisi tablo çizgilerine değerse aradaki boşluk
        // tek hücreli bir satır sanılır; fotoğrafta iki tablo birleşince bu satır ortada kalır.
        // Resmi formda her satırda en az iki hücre (etiket + değer) olduğundan tek hücreli satırlar atılır.
        private static void TekHucreliSatirlariAt(TespitEdilenTablo tablo)
        {
            if (tablo.Satirlar.Count > 1) tablo.Satirlar.RemoveAll(satir => satir.Count == 1);
        }

        // Fotoğrafta iki tablo arasındaki boşluk kaybolunca ikisi tek tablo görünür.
        // Bulunan tablonun satır sayısı, sıradaki şablon tablolarının satır sayıları toplamına
        // tam eşitse o satır sayılarına göre bölünür; eşit değilse dokunulmaz.
        public List<TespitEdilenTablo> SablonaGoreBol(List<TespitEdilenTablo> bulunanlar)
        {
            var sonuc = new List<TespitEdilenTablo>();
            int s = 0; // sıradaki şablon tablosu
            foreach (var tablo in bulunanlar)
            {
                int toplam = 0, adet = 0;
                while (s + adet < _sablon.Tablolar.Count && toplam < tablo.Satirlar.Count)
                    toplam += _sablon.Tablolar[s + adet++].SatirSayisi;

                if (adet > 1 && toplam == tablo.Satirlar.Count)
                {
                    int bas = 0;
                    for (int i = 0; i < adet; i++)
                    {
                        var satirlar = tablo.Satirlar.Skip(bas).Take(_sablon.Tablolar[s + i].SatirSayisi).ToList();
                        bas += satirlar.Count;
                        sonuc.Add(new TespitEdilenTablo
                        {
                            Satirlar = satirlar,
                            Cerceve = satirlar.SelectMany(x => x).Aggregate((a, b) => a | b)
                        });
                    }
                    s += adet;
                }
                else
                {
                    sonuc.Add(tablo);
                    s++;
                }
            }
            return sonuc;
        }

        // Sağlık yardım statüsü kutuları, kaşe/imza ve onay kısımları (mürekkep oranına göre).
        // kelimeler: bu bölgelerdeki basılı şablon yazısını maskelemek için (sayfa koordinatında).
        // kelimeKutulariVar false ise (fotoğraf, şablon yazısı ayrılamaz) onaylarda yalnızca şablondaki
        // doldurma yerlerine bakılır; doldurma yeri tanımlı değilse onay "okunamadı" kalır.
        public void KutuVeOnaylariOku(Mat gri, List<TespitEdilenTablo> tablolar, List<SayfaKelimesi> kelimeler, AnalizSonucu sonuc,
                                      bool kelimeKutulariVar = true)
        {
            var esik = _sablon.Goruntu;
            using var murekkep = SayfaKalibrasyonu.MurekkepMaskesi(gri, esik);

            // 2) Sağlık yardım statüsü kutuları
            var kutuAyari = _sablon.SaglikKutulari;
            var kutuHucresi = HucreBul(tablolar, kutuAyari);
            var kutular = kutuHucresi == null ? null
                : MurekkepAnalizi.KutulariOku(murekkep,
                      SayfaKalibrasyonu.Daralt(SayfaKalibrasyonu.AltBolge(kutuHucresi.Value, kutuAyari), esik.HucreKenarPayiPx),
                      kutuAyari.KutuSayisi, esik);
            if (kutular == null)
                sonuc.OkunamayanAlanlar.Add(kutuAyari.Anahtar);
            else
                for (int i = 0; i < kutular.Count; i++)
                    if (kutular[i]) sonuc.IsaretliKutular.Add($"{kutuAyari.Anahtar}.{i + 1}");

            // 3) Kaşe/imza ve onay kısımları: basılı şablon yazısı maskelenir, kalan mürekkebe bakılır
            // Kaşe hücresindeki "İmza / Kaşe" yazısı fotoğrafta maskelenemese de eşiğin çok altında kalır (≈0,01)
            sonuc.ImzaKase.KaseImzaVar = BolgeDoluMu(murekkep, tablolar, kelimeler, _sablon.KaseBolgesi, esik.KaseMurekkepEsigi);
            if (kelimeKutulariVar)
            {
                sonuc.ImzaKase.OgrenciOnayiDolu = BolgeDoluMu(murekkep, tablolar, kelimeler, _sablon.OgrenciOnayBolgesi, esik.OnayMurekkepEsigi);
                sonuc.ImzaKase.DanismanOnayiDolu = BolgeDoluMu(murekkep, tablolar, kelimeler, _sablon.DanismanOnayBolgesi, esik.OnayMurekkepEsigi);
            }
            else
            {
                sonuc.ImzaKase.OgrenciOnayiDolu = DoldurmaYeriDoluMu(murekkep, tablolar, _sablon.OgrenciOnayBolgesi, esik.OnayMurekkepEsigi);
                sonuc.ImzaKase.DanismanOnayiDolu = DoldurmaYeriDoluMu(murekkep, tablolar, _sablon.DanismanOnayBolgesi, esik.OnayMurekkepEsigi);
            }

            if (sonuc.ImzaKase.KaseImzaVar == null) sonuc.OkunamayanAlanlar.Add("KaseImza");
            if (sonuc.ImzaKase.OgrenciOnayiDolu == null) sonuc.OkunamayanAlanlar.Add("OgrenciOnayi");
            if (sonuc.ImzaKase.DanismanOnayiDolu == null) sonuc.OkunamayanAlanlar.Add("DanismanOnayi");
        }

        private bool? BolgeDoluMu(Mat murekkep, List<TespitEdilenTablo> tablolar, List<SayfaKelimesi> kelimeler,
                                  BolgeAyari ayar, double esikDegeri)
        {
            var hucre = HucreBul(tablolar, ayar);
            if (hucre == null) return null;

            var bolge = SayfaKalibrasyonu.Daralt(SayfaKalibrasyonu.AltBolge(hucre.Value, ayar), _sablon.Goruntu.HucreKenarPayiPx);
            int pay = _sablon.Goruntu.KelimeMaskePayiPx;
            var sablonYazilari = kelimeler
                .Where(k => bolge.Contains(SayfaKalibrasyonu.Merkez(k.Bolge)))
                .Where(k => MetinYardimcisi.SablonKelimesiMi(k.Metin, ayar.SablonMetni))
                .Select(k => new Rect(k.Bolge.X - pay, k.Bolge.Y - pay, k.Bolge.Width + 2 * pay, k.Bolge.Height + 2 * pay));

            return MurekkepAnalizi.Oran(murekkep, bolge, sablonYazilari) >= esikDegeri;
        }

        // Fotoğraf yolu: doldurma yerlerinden herhangi birindeki mürekkep oranı eşiği geçerse bölge doludur
        private bool? DoldurmaYeriDoluMu(Mat murekkep, List<TespitEdilenTablo> tablolar, BolgeAyari ayar, double esikDegeri)
        {
            var hucre = HucreBul(tablolar, ayar);
            if (hucre == null || ayar.DoldurmaYerleri.Count == 0) return null;

            var bolge = SayfaKalibrasyonu.Daralt(SayfaKalibrasyonu.AltBolge(hucre.Value, ayar), _sablon.Goruntu.HucreKenarPayiPx);
            return ayar.DoldurmaYerleri
                .Select(y => new Rect(bolge.X + (int)(bolge.Width * y.X), bolge.Y + (int)(bolge.Height * y.Y),
                                      Math.Max(1, (int)(bolge.Width * y.Genislik)), Math.Max(1, (int)(bolge.Height * y.Yukseklik))))
                .Any(r => MurekkepAnalizi.Oran(murekkep, r) >= esikDegeri);
        }

        // Şablondaki tablo/satır/sütun adresine karşılık gelen hücre
        public static Rect? HucreBul(List<TespitEdilenTablo> tablolar, BolgeAyari ayar) =>
            HucreBul(tablolar, ayar.Tablo, ayar.Satir, ayar.Sutun);

        public static Rect? HucreBul(List<TespitEdilenTablo> tablolar, int tablo, int satir, int sutun)
        {
            if (tablo < 0 || tablo >= tablolar.Count) return null;
            var satirlar = tablolar[tablo].Satirlar;
            if (satir < 0 || satir >= satirlar.Count || sutun < 0 || sutun >= satirlar[satir].Count) return null;
            return satirlar[satir][sutun];
        }

        private static string HucreMetni(Rect hucre, List<SayfaKelimesi> kelimeler, int satirToleransi)
        {
            var icindekiler = kelimeler.Where(k => hucre.Contains(SayfaKalibrasyonu.Merkez(k.Bolge))).ToList();

            // Önce satırlara (üst kenar yakınlığına göre), sonra soldan sağa sıralanır
            var satirlar = new List<List<SayfaKelimesi>>();
            foreach (var k in icindekiler.OrderBy(k => k.Bolge.Y))
            {
                var satir = satirlar.LastOrDefault();
                if (satir != null && Math.Abs(satir[0].Bolge.Y - k.Bolge.Y) <= satirToleransi) satir.Add(k);
                else satirlar.Add(new List<SayfaKelimesi> { k });
            }

            return string.Join(" ", satirlar.SelectMany(s => s.OrderBy(k => k.Bolge.X)).Select(k => k.Metin));
        }
    }
}
