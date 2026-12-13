using System;
using System.Collections.Generic;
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

        // Kural bir alanı kesin denetleyemedi (okunamadı ya da OCR okuma hatası şüphesi):
        // belge otomatik onaylanmaz, "İnceleniyor" kalır ve admin elle inceler
        public bool ElleKontrolGerekli { get; set; }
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

        // Belgeden okunamayan alanlar hata sayılmaz; kural bunları denetleyemediğini uyarı olarak bildirir
        public static KuralSonucu ElleKontrolSonucu(string kuralAdi, IEnumerable<string> alanlar)
        {
            var sonuc = UyariSonucu(kuralAdi, "Elle kontrol gerekli (belgeden okunamadı): " + string.Join(", ", alanlar) + ".");
            sonuc.ElleKontrolGerekli = true;
            return sonuc;
        }
    }

    public class TcKimlikDogrulayici : IKuralDenetleyici
    {
        public string KuralAdi => "T.C. / Yabancı Kimlik Doğrulaması";

        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            if (belge != null && belge.OkunamadiMi("TcKimlikUyruk"))
                return KuralSonucu.ElleKontrolSonucu(KuralAdi, new[] { "T.C. kimlik no / uyruk" });

            if (belge == null || string.IsNullOrWhiteSpace(belge.TcKimlikNo))
                return KuralSonucu.HataliSonuc(KuralAdi, "Belgede T.C. Kimlik numarası bulunamadı.");

            string belgedekiTc = belge.TcKimlikNo.Trim();

            // Veri tabanıyla karşılaştırma artık OgrenciBilgiKarsilastirmaDogrulayici'de (4.3) yapılır;
            // bu kural yalnızca numaranın biçimini ve resmi algoritmayı denetler.

            // Uyruk metni tek bir yerde (UyrukCevirici) yorumlanır: "Yabancı", "Yabanci", "YABANCI", "T.C." hepsi tanınır.
            // Önce belgede yazan uyruk kullanılır; belgede yoksa öğrencinin kütükteki uyruğu.
            string uyrukMetni = !string.IsNullOrWhiteSpace(belge.Uyruk) ? belge.Uyruk : (ogrenci?.Uyruk ?? string.Empty);
            bool yabanciMi = UyrukCevirici.TryCevir(uyrukMetni, out var uyruk)
                             && uyruk == UyrukTuru.Yabanci;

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

            if (!AlgoritmayaUyarMi(belgedekiTc))
                return KuralSonucu.HataliSonuc(KuralAdi, "Girilen T.C. Kimlik numarası resmi doğrulama algoritmasına uymuyor.");

            return KuralSonucu.BasariliSonuc(KuralAdi);
        }

        // 11 haneli, 0 ile başlamayan ve 10./11. haneleri resmi algoritmaya uyan numara
        public static bool AlgoritmayaUyarMi(string tc)
        {
            if (tc.Length != 11 || !Regex.IsMatch(tc, @"^[0-9]+$") || tc.StartsWith("0")) return false;

            int[] haneler = tc.Select(c => c - '0').ToArray();
            int tekHaneToplam = haneler[0] + haneler[2] + haneler[4] + haneler[6] + haneler[8];
            int ciftHaneToplam = haneler[1] + haneler[3] + haneler[5] + haneler[7];

            int hesaplananOnuncuHane = ((tekHaneToplam * 7) - ciftHaneToplam) % 10;
            if (hesaplananOnuncuHane < 0) hesaplananOnuncuHane += 10;

            int hesaplananOnBirinciHane = haneler.Take(10).Sum() % 10;

            return haneler[9] == hesaplananOnuncuHane && haneler[10] == hesaplananOnBirinciHane;
        }
    }
}