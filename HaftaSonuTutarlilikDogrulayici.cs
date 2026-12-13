using System;
using System.Linq;
using StajSistemi.Modeller;

namespace StajSistemi.Dogrulama.Kurallar
{
    // Belgedeki "Hafta Sonu Çalışılıyor mu? (E/H)" cevabı ile öğrencinin panelde seçtiği
    // haftalık günler çelişiyorsa uyarı verilir. Hata değildir, belgeyi reddetmez.
    public class HaftaSonuTutarlilikDogrulayici : IKuralDenetleyici
    {
        public string KuralAdi => "Hafta Sonu Çalışma Tutarlılığı";

        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            // Belgede E/H okunamadıysa karşılaştırma yapılamaz (okunamayan alanlar ayrıca raporlanır)
            if (belge.HaftaSonuCalisiliyorMu == null)
                return KuralSonucu.BasariliSonuc(KuralAdi);

            bool haftaSonuSecildi = belge.SecilenHaftalikGunler
                .Any(g => g == DayOfWeek.Saturday || g == DayOfWeek.Sunday);

            if (belge.HaftaSonuCalisiliyorMu == true && !haftaSonuSecildi)
                return KuralSonucu.UyariSonucu(KuralAdi,
                    "Belgede hafta sonu çalışıldığı (E) yazıyor, ancak panelde hafta sonu günü seçilmedi.");

            if (belge.HaftaSonuCalisiliyorMu == false && haftaSonuSecildi)
                return KuralSonucu.UyariSonucu(KuralAdi,
                    "Belgede hafta sonu çalışılmadığı (H) yazıyor, ancak panelde hafta sonu günü seçildi.");

            return KuralSonucu.BasariliSonuc(KuralAdi);
        }
    }
}
