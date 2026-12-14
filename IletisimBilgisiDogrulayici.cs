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

        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            var hatalar = new List<string>();
            var elleKontrol = new List<string>(); // belgeden okunamayan alanlar: hata değil

            if (belge.OkunamadiMi("IkametgahAdresi")) elleKontrol.Add("İkametgâh adresi");
            else AdresiDenetle(belge.OgrenciAdresi, hatalar);

            if (belge.OkunamadiMi("EpostaTelefon")) elleKontrol.Add("E-posta / telefon");
            else TelefonVeEpostayiDenetle(belge.OgrenciTelefonu, belge.OgrenciEposta, hatalar);

            // Bilgi notu raporda görünür ama elle kontrol istemez (taşan el yazısı komşu hücreden alındı)
            var bilgiNotlari = new List<string>();
            if (belge.KomsuHucreNotu.Length > 0) bilgiNotlari.Add("Bilgi: " + belge.KomsuHucreNotu);

            if (hatalar.Count > 0)
                return KuralSonucu.HataliSonuc(KuralAdi, string.Join("\n", hatalar.Concat(bilgiNotlari).Select(h => "• " + h)));

            if (elleKontrol.Count > 0)
            {
                var sonuc = KuralSonucu.ElleKontrolSonucu(KuralAdi, elleKontrol);
                if (bilgiNotlari.Count > 0) sonuc.UyariMesaji += "\n" + string.Join("\n", bilgiNotlari.Select(b => "• " + b));
                return sonuc;
            }

            return bilgiNotlari.Count > 0
                ? KuralSonucu.UyariSonucu(KuralAdi, string.Join("\n", bilgiNotlari.Select(b => "• " + b)))
                : KuralSonucu.BasariliSonuc(KuralAdi);
        }

        // Adres: Mahalle, Cadde/Sokak/Bulvar, No, Daire, İlçe/İl. Parçalar virgüle göre değil anahtar kelimelere
        // göre bulunur (AdresAyristirici); virgüllü/virgülsüz ve "No:15" / "No: 15" yazımları aynı kabul edilir.
        // Eksik parçaların hepsi tek mesajda adıyla raporlanır. Hesap oluşturma / düzeltme formu da bunu kullanır.
        public static void AdresiDenetle(string? adres, List<string> hatalar)
        {
            if (string.IsNullOrWhiteSpace(adres))
            {
                hatalar.Add("Öğrenci adresi boş bırakılamaz.");
                return;
            }

            var parcalar = AdresAyristirici.Ayristir(adres);
            if (!parcalar.TamMi)
                hatalar.Add($"Adreste eksik parça var (\"{adres.Trim()}\"): {string.Join(", ", parcalar.Eksikler)} bulunamadı. "
                            + "Adres Mahalle, Cadde/Sokak/Bulvar, No, Daire ve İlçe/İl bilgilerini içermelidir.");
        }

        // Telefon ve e-postanın ikisi de zorunlu. Biri boşsa ayrıca biçim hatası verilmez,
        // tek bir "zorunludur" mesajı gösterilir; dolu olanın biçimi yine kontrol edilir. Hesap formu da bunu kullanır.
        public static void TelefonVeEpostayiDenetle(string? telefon, string? eposta, List<string> hatalar)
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
    }
}
