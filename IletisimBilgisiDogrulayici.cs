using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using StajSistemi.Modeller;

namespace StajSistemi.Dogrulama.Kurallar
{
    // 6.1 Alan format kontrolleri: öğrencinin adres, telefon ve e-posta bilgileri
    // belgede beklenen biçimde mi?
    public class IletisimBilgisiDogrulayici : IKuralDenetleyici
    {
        public string KuralAdi => "Öğrenci İletişim Bilgileri Doğrulaması";

        private static readonly Regex TelefonBicimi = new(@"^\+90 \d{3} \d{3} \d{2} \d{2}$");
        private static readonly Regex EpostaBicimi = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        // Daire parçası: "D:5", "D.5", "D 5", "Daire 12" geçer; "Derince" geçmez (ardından numara gelmeli).
        // Kalıp küçük harfle yazıldı; parça önce Türkçe kurallarla küçültülür ("DAİRE" → "daire").
        private static readonly Regex DaireBicimi = new(@"^(d|daire)\s*[:.]?\s*\d+");

        // "mah" ile "MAH", "İl" ile "il" eşleşsin diye Türkçe kurallarla, büyük/küçük harf duyarsız karşılaştırılır
        private static readonly CultureInfo TurkceKultur = new("tr-TR");
        private static readonly CompareInfo Turkce = TurkceKultur.CompareInfo;
        private const CompareOptions HarfDuyarsiz = CompareOptions.IgnoreCase;

        private const int AdresParcaSayisi = 5;

        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            var hatalar = new List<string>();
            var elleKontrol = new List<string>(); // belgeden okunamayan alanlar: hata değil

            if (belge.OkunamadiMi("IkametgahAdresi")) elleKontrol.Add("İkametgâh adresi");
            else AdresiDenetle(belge.OgrenciAdresi, hatalar);

            if (belge.OkunamadiMi("EpostaTelefon")) elleKontrol.Add("E-posta / telefon");
            else TelefonVeEpostayiDenetle(belge.OgrenciTelefonu, belge.OgrenciEposta, hatalar);

            if (hatalar.Count > 0)
                return KuralSonucu.HataliSonuc(KuralAdi, string.Join("\n", hatalar.Select(h => "• " + h)));

            return elleKontrol.Count > 0
                ? KuralSonucu.ElleKontrolSonucu(KuralAdi, elleKontrol)
                : KuralSonucu.BasariliSonuc(KuralAdi);
        }

        // Adres: "Mahalle, Cadde/Sokak/Bulvar, No, Daire, İlçe/İl" sırasıyla virgülle ayrılmış 5 parça
        private static void AdresiDenetle(string? adres, List<string> hatalar)
        {
            if (string.IsNullOrWhiteSpace(adres))
            {
                hatalar.Add("Öğrenci adresi boş bırakılamaz.");
                return;
            }

            string[] parcalar = adres.Split(',').Select(p => p.Trim()).ToArray();

            if (parcalar.Length != AdresParcaSayisi)
                hatalar.Add($"Adres virgülle ayrılmış {AdresParcaSayisi} parçadan oluşmalıdır (Mahalle, Cadde/Sokak/Bulvar, No, Daire, İlçe/İl); girilen adreste {parcalar.Length} parça var.");

            // Parça sayısı eksik/fazla olsa da var olan parçalar sırasıyla kontrol edilir;
            // böylece hangi parçanın eksik ya da yanlış yerde olduğu görülebilir.
            if (parcalar.Length > 0 && !Iceriyor(parcalar[0], "Mah"))
                hatalar.Add($"Adresin 1. parçası (\"{parcalar[0]}\") mahalle bilgisi olmalı, \"Mah\" içermelidir.");

            if (parcalar.Length > 1 && !Iceriyor(parcalar[1], "Cad") && !Iceriyor(parcalar[1], "Sok") && !Iceriyor(parcalar[1], "Bul"))
                hatalar.Add($"Adresin 2. parçası (\"{parcalar[1]}\") cadde, sokak veya bulvar bilgisi olmalı, \"Cad\", \"Sok\" veya \"Bul\" içermelidir.");

            if (parcalar.Length > 2 && !Iceriyor(parcalar[2], "No"))
                hatalar.Add($"Adresin 3. parçası (\"{parcalar[2]}\") kapı numarası olmalı, \"No\" içermelidir.");

            if (parcalar.Length > 3 && !DaireBicimi.IsMatch(parcalar[3].ToLower(TurkceKultur)))
                hatalar.Add($"Adresin 4. parçası (\"{parcalar[3]}\") daire bilgisi olmalı, \"D:5\" veya \"Daire 5\" gibi \"D\"/\"Daire\" ve ardından daire numarası içermelidir.");

            if (parcalar.Length > 4 && !IlceIlBiciminde(parcalar[4]))
                hatalar.Add($"Adresin 5. parçası (\"{parcalar[4]}\") \"İlçe/İl\" biçiminde olmalıdır (örn. İzmit/Kocaeli).");
        }

        // Telefon ve e-postanın ikisi de zorunlu. Biri boşsa ayrıca biçim hatası verilmez,
        // tek bir "zorunludur" mesajı gösterilir; dolu olanın biçimi yine kontrol edilir.
        private static void TelefonVeEpostayiDenetle(string? telefon, string? eposta, List<string> hatalar)
        {
            bool telefonBos = string.IsNullOrWhiteSpace(telefon);
            bool epostaBos = string.IsNullOrWhiteSpace(eposta);

            if (telefonBos || epostaBos)
                hatalar.Add("E-posta ve telefon bilgisinin ikisi de zorunludur.");

            if (!telefonBos && !TelefonBicimi.IsMatch(telefon!.Trim()))
                hatalar.Add($"Telefon numarası (\"{telefon.Trim()}\") \"+90 532 123 45 67\" biçiminde olmalıdır.");

            if (!epostaBos && !EpostaBicimi.IsMatch(eposta!.Trim()))
                hatalar.Add($"E-posta adresi (\"{eposta.Trim()}\") geçerli değil; \"ad@alanadi.com\" biçiminde olmalıdır.");
        }

        private static bool Iceriyor(string parca, string aranan) =>
            Turkce.IndexOf(parca, aranan, HarfDuyarsiz) >= 0;

        // "/" olmalı ve iki tarafı da dolu olmalı
        private static bool IlceIlBiciminde(string parca)
        {
            string[] taraflar = parca.Split('/');
            return taraflar.Length == 2
                && !string.IsNullOrWhiteSpace(taraflar[0])
                && !string.IsNullOrWhiteSpace(taraflar[1]);
        }
    }
}
