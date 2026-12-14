using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace StajSistemi.Dogrulama.Kurallar
{
    // Belgeden okunan bir alanın başka bir kaynakla karşılaştırılma sonucu
    public enum KarsilastirmaDurumu
    {
        Ayni,
        Farkli,
        OcrFarki,   // belge OCR ile okundu ve fark 1-2 karakter: okuma hatası olabilir, elle kontrol gerekir
        BelgedeBos
    }

    // Belgeden okunan değerleri öğrencinin hesabıyla (4.3), öğrencinin beyanıyla ve admin'in veri setiyle karşılaştıran
    // ortak kod. Normalleştirme (büyük/küçük harf, boşluk, adres ve telefon yazımı) ve OCR toleransı tek yerde tanımlıdır.
    public static class AlanKarsilastirici
    {
        // OCR ile okunan değerde bu kadar karaktere kadar fark "okuma hatası olabilir" sayılır
        public const int OcrToleransKarakter = 2;

        private static readonly CultureInfo TurkceKultur = new("tr-TR");

        public static (KarsilastirmaDurumu Durum, int Uzaklik) Karsilastir(string? belgedeki, string? karsilastirilan,
                                                                          Func<string, string> normallestir, bool ocr)
        {
            if (string.IsNullOrWhiteSpace(belgedeki)) return (KarsilastirmaDurumu.BelgedeBos, 0);

            string belgeNormal = normallestir(belgedeki);
            string digerNormal = normallestir(karsilastirilan ?? string.Empty);
            if (belgeNormal == digerNormal) return (KarsilastirmaDurumu.Ayni, 0);

            int uzaklik = DuzenlemeUzakligi(belgeNormal, digerNormal);
            return (ocr && uzaklik <= OcrToleransKarakter ? KarsilastirmaDurumu.OcrFarki : KarsilastirmaDurumu.Farkli, uzaklik);
        }

        // Kural raporu için: fark hatalar listesine, OCR şüphesi ocrSupheli listesine yazılır.
        // ocrSupheli null ise belge OCR ile okunmamıştır ve her fark hatadır.
        // kaynakAdi mesajdaki karşılaştırılan tarafın adıdır: "hesapta", "beyanınızda" ...
        public static void MetinKarsilastir(List<string> hatalar, List<string>? ocrSupheli, string alanAdi,
                                            string? belgedeki, string? karsilastirilan, Func<string, string> normallestir,
                                            string kaynakAdi)
        {
            var (durum, uzaklik) = Karsilastir(belgedeki, karsilastirilan, normallestir, ocrSupheli != null);
            string fark = $"belgede \"{belgedeki?.Trim()}\", {kaynakAdi} \"{karsilastirilan}\"";

            switch (durum)
            {
                case KarsilastirmaDurumu.BelgedeBos:
                    hatalar.Add($"{alanAdi}: belgede yazılı değil veya okunamadı.");
                    break;
                case KarsilastirmaDurumu.OcrFarki:
                    ocrSupheli!.Add($"{alanAdi}: OCR okuma hatası olabilir, elle kontrol gerekli ({fark}, {uzaklik} karakter fark).");
                    break;
                case KarsilastirmaDurumu.Farkli:
                    hatalar.Add($"{alanAdi}: {fark}.");
                    break;
            }
        }

        // Levenshtein uzaklığı: birini diğerine çevirmek için gereken en az harf ekleme/silme/değiştirme sayısı
        public static int DuzenlemeUzakligi(string a, string b)
        {
            var onceki = new int[b.Length + 1];
            var simdiki = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) onceki[j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                simdiki[0] = i;
                for (int j = 1; j <= b.Length; j++)
                {
                    int degistirme = onceki[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                    simdiki[j] = Math.Min(degistirme, Math.Min(onceki[j] + 1, simdiki[j - 1] + 1));
                }
                (onceki, simdiki) = (simdiki, onceki);
            }
            return onceki[b.Length];
        }

        // Büyük/küçük harf (tr-TR) ve fazla boşluk farkı uyuşmazlık sayılmaz
        public static string MetniNormallestir(string metin) =>
            Regex.Replace(metin.Trim(), @"\s+", " ").ToUpper(TurkceKultur);

        // Kimlik ve öğrenci numarasında yalnızca baştaki/sondaki boşluk yok sayılır
        public static string Kirp(string metin) => metin.Trim();

        public static string EpostayiNormallestir(string eposta) => eposta.Trim().ToLowerInvariant();

        // Adres anahtar kelimelere göre parçalanabiliyorsa (AdresAyristirici) parçalardan tek biçim kurulur:
        // virgül, boşluk ve "Mahallesi"/"Mah." gibi yazım farkları fark sayılmaz. Parçalanamazsa
        // eskisi gibi yalnızca boşluk ve büyük/küçük harf normalize edilir.
        public static string AdresiNormallestir(string adres)
        {
            var parcalar = AdresAyristirici.Ayristir(adres);
            return parcalar.TamMi
                ? Regex.Replace(parcalar.Normal(TurkceKultur), @"\s+", " ")
                : Regex.Replace(MetniNormallestir(adres), @"\s*,\s*", ", ");
        }

        // +90 555 111 22 33, 0555 111 22 33 ve 5551112233 aynı numaradır: son 10 rakam karşılaştırılır
        public static string TelefonuNormallestir(string telefon)
        {
            string rakamlar = new string(telefon.Where(char.IsAsciiDigit).ToArray());
            return rakamlar.Length > 10 ? rakamlar[^10..] : rakamlar;
        }

        // Firma adında boşluk ve noktalama farkı da yok sayılır: "ABC Yazılım A.Ş." ile "ABC Yazılım AŞ" aynıdır
        public static string FirmaAdiniNormallestir(string ad) =>
            Regex.Replace(MetniNormallestir(ad), @"[\s.,;:'""’\-]", "");
    }
}
