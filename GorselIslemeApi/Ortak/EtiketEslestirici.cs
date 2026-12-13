using GorselIslemeApi.Modeller;

namespace GorselIslemeApi.Ortak
{
    // Okuyuculardan gelen ortak yapı: belge tablolarının satır satır hücre metinleri.
    // Word belgesinde hücreler doğrudan XML'den, taranmış belgede görüntüdeki çizgilerden bulunur.
    public class OkunanHucre
    {
        public string Metin { get; set; } = string.Empty;

        // Yalnızca görüntü tabanlı okumada dolu: hücrenin sayfadaki dikdörtgeni (piksel)
        public OpenCvSharp.Rect? Bolge { get; set; }
    }

    public class OkunanTablo
    {
        public List<List<OkunanHucre>> Satirlar { get; set; } = new();

        public OkunanHucre? Hucre(int satir, int sutun) =>
            satir >= 0 && satir < Satirlar.Count && sutun >= 0 && sutun < Satirlar[satir].Count
                ? Satirlar[satir][sutun]
                : null;
    }

    // Etiket-değer eşleştirme: şablondaki her etiketi tabloda arar, değeri hemen sağındaki hücreden alır.
    public static class EtiketEslestirici
    {
        // bosMu: değer hücresinde metin yoksa çağrılır. Görüntüde mürekkep varsa (yazı var ama okunamadı)
        // false döndürür; böylece alan "boş" değil "okunamadı" sayılır. Word belgesinde null verilir.
        public static void AlanlariCikar(List<OkunanTablo> tablolar, SablonAyarlari sablon, AnalizSonucu sonuc,
                                         Func<OkunanHucre, bool>? metinsizHucreBosMu = null)
        {
            for (int t = 0; t < sablon.Tablolar.Count; t++)
            {
                var sablonTablosu = sablon.Tablolar[t];
                var bulunanlar = new HashSet<string>();

                if (t < tablolar.Count)
                {
                    foreach (var satir in tablolar[t].Satirlar)
                    {
                        int i = 0;
                        while (i < satir.Count)
                        {
                            var alan = EtiketBul(satir[i].Metin, sablonTablosu);
                            if (alan == null || bulunanlar.Contains(alan.Anahtar))
                            {
                                i++;
                                continue;
                            }

                            bulunanlar.Add(alan.Anahtar);

                            // Kutu alanlarının değeri ayrı okunur (onay kutuları)
                            if (alan.Tur == "Metin")
                            {
                                var degerHucresi = i + 1 < satir.Count ? satir[i + 1] : null;
                                DegeriYaz(alan.Anahtar, degerHucresi, sonuc, metinsizHucreBosMu);
                            }

                            i += 2; // etiket + değer hücresi
                        }
                    }
                }

                foreach (var alan in sablonTablosu.Alanlar.Where(a => a.Tur == "Metin" && !bulunanlar.Contains(a.Anahtar)))
                    sonuc.OkunamayanAlanlar.Add(alan.Anahtar);
            }
        }

        private static void DegeriYaz(string anahtar, OkunanHucre? hucre, AnalizSonucu sonuc,
                                      Func<OkunanHucre, bool>? metinsizHucreBosMu)
        {
            string deger = BosluklariSadelestir(hucre?.Metin);

            if (deger.Length > 0)
                sonuc.OkunanAlanlar[anahtar] = deger;
            else if (hucre == null)
                sonuc.OkunamayanAlanlar.Add(anahtar);
            else if (metinsizHucreBosMu == null || metinsizHucreBosMu(hucre))
                sonuc.BosAlanlar.Add(anahtar);
            else
                sonuc.OkunamayanAlanlar.Add(anahtar); // hücrede yazı var ama metne çevrilemedi
        }

        // Aynı hücre birden fazla etiketle başlayabilir ("Adı" / "Adı Soyadı"): en uzun eşleşen seçilir
        private static SablonAlani? EtiketBul(string hucreMetni, SablonTablosu tablo)
        {
            string sade = MetinYardimcisi.Sadelestir(hucreMetni);
            if (sade.Length == 0) return null;

            return tablo.Alanlar
                .Select(a => new { Alan = a, Etiket = MetinYardimcisi.Sadelestir(a.Etiket) })
                .Where(x => MetinYardimcisi.EtiketleBasliyor(sade, x.Etiket))
                .OrderByDescending(x => x.Etiket.Length)
                .Select(x => x.Alan)
                .FirstOrDefault();
        }

        public static string BosluklariSadelestir(string? metin) =>
            string.Join(' ', (metin ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
