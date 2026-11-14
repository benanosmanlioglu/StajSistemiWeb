using System;
using System.Linq;
using System.Text.RegularExpressions;
using StajSistemi.Modeller;

namespace StajSistemi.Dogrulama.Kurallar
{
    public class KuralSonucu
    {
        public string KuralAdi { get; set; } = string.Empty;
        public bool Basarili { get; set; }
        public bool UyariMi { get; set; }
        public string? HataMesaji { get; set; }
        public string? UyariMesaji { get; set; }
        public DateTime DenetimZamani { get; set; } = DateTime.Now;

        public static KuralSonucu BasariliSonuc(string kuralAdi)
        {
            return new KuralSonucu { KuralAdi = kuralAdi, Basarili = true };
        }

        public static KuralSonucu HataliSonuc(string kuralAdi, string hataMesaji)
        {
            return new KuralSonucu { KuralAdi = kuralAdi, Basarili = false, HataMesaji = hataMesaji };
        }

        public static KuralSonucu UyariSonucu(string kuralAdi, string uyariMesaji)
        {
            return new KuralSonucu { KuralAdi = kuralAdi, Basarili = true, UyariMi = true, UyariMesaji = uyariMesaji };
        }
    }

    public class TcKimlikDogrulayici : IKuralDenetleyici
    {
        public string KuralAdi => "T.C. / Yabancı Kimlik Doğrulaması";

        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            if (belge == null || string.IsNullOrWhiteSpace(belge.TcKimlikNo))
                return KuralSonucu.HataliSonuc(KuralAdi, "Belgede T.C. Kimlik numarası bulunamadı.");

            if (ogrenci == null || string.IsNullOrWhiteSpace(ogrenci.TcKimlikNo))
                return KuralSonucu.HataliSonuc(KuralAdi, "Öğrenci kütük bilgisi eksik.");

            string belgedekiTc = belge.TcKimlikNo.Trim();
            string ogrenciTc = ogrenci.TcKimlikNo.Trim();

            if (belgedekiTc != ogrenciTc)
                return KuralSonucu.HataliSonuc(KuralAdi, "Belgedeki kimlik numarası ile öğrencinin kütük kimlik numarası uyuşmuyor.");

            bool yabanciMi = !string.IsNullOrEmpty(ogrenci.Uyruk) && 
                             ogrenci.Uyruk.Equals("Yabanci", StringComparison.OrdinalIgnoreCase);

            if (yabanciMi)
            {
                if (belgedekiTc.Length != 11 || !belgedekiTc.StartsWith("99"))
                    return KuralSonucu.HataliSonuc(KuralAdi, "Yabancı uyruklu öğrencilerin kimlik numarası 11 haneli olmalı ve '99' ile başlamalıdır.");

                return KuralSonucu.BasariliSonuc(KuralAdi);
            }

            if (belgedekiTc.Length != 11 || !Regex.IsMatch(belgedekiTc, @"^[0-9]+$"))
                return KuralSonucu.HataliSonuc(KuralAdi, "T.C. Kimlik numarası 11 haneli rakamlardan oluşmalıdır.");

            if (belgedekiTc.StartsWith("0"))
                return KuralSonucu.HataliSonuc(KuralAdi, "T.C. Kimlik numarası '0' ile başlayamaz.");

            int[] haneler = belgedekiTc.Select(c => c - '0').ToArray();
            int tekHaneToplam = haneler[0] + haneler[2] + haneler[4] + haneler[6] + haneler[8];
            int ciftHaneToplam = haneler[1] + haneler[3] + haneler[5] + haneler[7];

            int hesaplananOnuncuHane = ((tekHaneToplam * 7) - ciftHaneToplam) % 10;
            if (hesaplananOnuncuHane < 0) hesaplananOnuncuHane += 10;

            int hesaplananOnBirinciHane = haneler.Take(10).Sum() % 10;

            if (haneler[9] != hesaplananOnuncuHane || haneler[10] != hesaplananOnBirinciHane)
                return KuralSonucu.HataliSonuc(KuralAdi, "Girilen T.C. Kimlik numarası resmi doğrulama algoritmasına uymuyor.");

            return KuralSonucu.BasariliSonuc(KuralAdi);
        }
    }
}