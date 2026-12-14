using System.Text.RegularExpressions;
using GorselIslemeApi.Modeller;

namespace GorselIslemeApi.Ortak
{
    // Taşan el yazısı (yalnızca OCR yolu): öğrenci e-posta / telefonunu kendi hücresine sığdıramayınca
    // komşu hücreye (ör. Öğretim yılı) yazabilir. E-posta / telefon alanı boşsa ya da biçimine uymuyorsa,
    // aynı tablodaki diğer hücrelerde e-posta ya da telefon kalıbı aranır; bulunan kısım bu alana taşınır
    // ve kaynak hücreden çıkarılır. Taşıma yalnızca sonuç "e-posta / telefon" biçimine uyuyorsa yapılır.
    public static class TasanMetinAyiklayici
    {
        public const string HedefAnahtar = "EpostaTelefon";

        private static readonly Regex EpostaArama = new(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(\.[A-Za-z0-9\-]+)*\.[A-Za-z]{2,}");
        // +90 555 111 22 33, 0555 111 22 33, 555 111 22 33 (öncesinde/sonrasında başka rakam olmamalı;
        // 11 haneli TC ya da 9 haneli öğrenci no telefon sayılmaz)
        private static readonly Regex TelefonArama = new(
            @"(?<![\d+])(?:\+\s*9\s*0[\s.\-]*|0[\s.\-]*)?\(?\d{3}\)?[\s.\-]*\d{3}[\s.\-]*\d{2}[\s.\-]*\d{2}(?!\d)");

        // Bu biçimlerdeki hücrelerde e-posta / telefon zaten beklenen içeriktir; oradan taşınmaz
        private static readonly HashSet<string> IletisimBicimleri = new() { "Eposta", "Telefon", "EpostaTelefon", "Web" };

        // hamlar: alan anahtarı → OCR metni (sadeleştirilmiş); taşıma yapılırsa yerinde güncellenir.
        // Dönüş: değerin alındığı hücrelerin anahtarları (boşsa hiçbir şey taşınmadı)
        public static List<string> Ayikla(Dictionary<string, string> hamlar, IEnumerable<SablonAlani> tablodakiAlanlar)
        {
            var kaynaklar = new List<string>();
            string hedefHam = hamlar.TryGetValue(HedefAnahtar, out var h) ? h : string.Empty;
            if (BicimDenetimi.Denetle("EpostaTelefon", hedefHam) != null) return kaynaklar; // alan zaten okundu

            // Alanın kendi hücresinde bulunan parça yerinde kalır; eksik parça komşu hücrelerde aranır
            string? eposta = EpostaArama.Match(hedefHam) is { Success: true } he ? he.Value : null;
            string? telefon = TelefonArama.Match(hedefHam) is { Success: true } ht ? ht.Value : null;
            var cikarilacaklar = new List<(string Anahtar, Match Eslesme)>();

            foreach (var alan in tablodakiAlanlar)
            {
                if (alan.Anahtar == HedefAnahtar || IletisimBicimleri.Contains(alan.Bicim)) continue;
                if (!hamlar.TryGetValue(alan.Anahtar, out var ham) || ham.Length == 0) continue;

                if (eposta == null && EpostaArama.Match(ham) is { Success: true } e)
                {
                    eposta = e.Value;
                    cikarilacaklar.Add((alan.Anahtar, e));
                }
                if (telefon == null && TelefonArama.Match(ham) is { Success: true } t)
                {
                    telefon = t.Value;
                    cikarilacaklar.Add((alan.Anahtar, t));
                }
            }

            if (cikarilacaklar.Count == 0 || eposta == null || telefon == null) return kaynaklar;
            string? birlesik = BicimDenetimi.Denetle("EpostaTelefon", $"{eposta} / {telefon}");
            if (birlesik == null) return kaynaklar;

            // Kaynak hücrelerden taşınan kısım çıkarılır (aynı hücrede iki eşleşme varsa sondan başa doğru)
            foreach (var grup in cikarilacaklar.GroupBy(c => c.Anahtar))
            {
                string metin = hamlar[grup.Key];
                foreach (var (_, m) in grup.OrderByDescending(c => c.Eslesme.Index))
                    metin = metin.Remove(m.Index, m.Length);
                hamlar[grup.Key] = BicimDenetimi.Sadelestir(metin);
                kaynaklar.Add(grup.Key);
            }
            hamlar[HedefAnahtar] = birlesik;
            return kaynaklar;
        }
    }
}
