using System;
using System.Collections.Generic;
using StajSistemi.Modeller;

namespace StajSistemi.Dogrulama.Kurallar
{
    public class StajTarihDogrulayici : IKuralDenetleyici
    {
        public string KuralAdi => "Staj Tarihi ve İş Günü Doğrulaması";

        // Türkiye resmi tatilleri (Sabit liste veya veritabanından alınabilir)
        private readonly HashSet<DateTime> _resmiTatiller = new()
        {
            new DateTime(2026, 1, 1),   // Yılbaşı
            new DateTime(2026, 4, 23),  // Ulusal Egemenlik ve Çocuk Bayramı
            new DateTime(2026, 5, 1),   // Emek ve Dayanışma Günü
            new DateTime(2026, 5, 19),  // Atatürk'ü Anma, Gençlik ve Spor Bayramı
            new DateTime(2026, 7, 15),  // Demokrasi ve Milli Birlik Günü
            new DateTime(2026, 8, 30),  // Zafer Bayramı
            new DateTime(2026, 10, 29)  // Cumhuriyet Bayramı
        };

        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            // 1. KONTROL: 30 Gün Kuralı (Teslim tarihi staj başlangıcından en az 30 gün önce olmalı)
            TimeSpan teslimFarki = belge.BaslangicTarihi.Date - belge.YuklemeTarihi.Date;
            if (teslimFarki.TotalDays < 30)
            {
                DateTime onerilenTeslim = belge.BaslangicTarihi.AddDays(-30);
                return KuralSonucu.HataliSonuc(KuralAdi, 
                    $"Evrak, staj başlangıç tarihinden en az 30 gün önce teslim edilmelidir. Önerilen son teslim tarihi: {onerilenTeslim:dd.MM.yyyy}");
            }

            // 2. KONTROL: Başlangıç tarihi bitiş tarihinden sonra olamaz
            if (belge.BaslangicTarihi >= belge.BitisTarihi)
            {
                return KuralSonucu.HataliSonuc(KuralAdi, "Staj başlangıç tarihi, bitiş tarihinden sonra veya aynı gün olamaz.");
            }

            // 3. KONTROL: Seçilen haftalık günlere ve tatillere göre fiili staj gününü hesaplama
            int hesaplananFiiliGun = 0;
            
            // Eğer öğrenci haftalık gün seçmediyse varsayılan olarak hafta içini (Pazartesi-Cuma) baz al
            var calismaGunleri = (belge.SecilenHaftalikGunler != null && belge.SecilenHaftalikGunler.Count > 0)
                ? belge.SecilenHaftalikGunler
                : new List<DayOfWeek> { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

            for (DateTime tarih = belge.BaslangicTarihi.Date; tarih <= belge.BitisTarihi.Date; tarih = tarih.AddDays(1))
            {
                // Seçilen günlerden biri mi?
                if (calismaGunleri.Contains(tarih.DayOfWeek))
                {
                    // Resmi tatil değilse staj gününe dahil et
                    if (!_resmiTatiller.Contains(tarih.Date))
                    {
                        hesaplananFiiliGun++;
                    }
                }
            }

            // 4. KONTROL: Hesaplanan iş gününün 20 veya 30 iş gününe denk gelmesi kuralı
            if (hesaplananFiiliGun != 20 && hesaplananFiiliGun != 30)
            {
                return KuralSonucu.HataliSonuc(KuralAdi, 
                    $"Hesaplanan staj süresi {hesaplananFiiliGun} iş günüdür. Staj süresi yalnızca 20 veya 30 iş günü olabilir.");
            }

            // Belgedeki ToplamIsGunu ile hesaplanan gün uyuşuyor mu?
            if (belge.ToplamIsGunu > 0 && belge.ToplamIsGunu != hesaplananFiiliGun)
            {
                return KuralSonucu.HataliSonuc(KuralAdi, 
                    $"Belgede beyan edilen ({belge.ToplamIsGunu} gün) ile takvimden hesaplanan ({hesaplananFiiliGun} gün) iş günü uyuşmuyor.");
            }

            return KuralSonucu.BasariliSonuc(KuralAdi);
        }
    }
}