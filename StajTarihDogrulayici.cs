using System;
using System.Collections.Generic;
using System.Linq;
using StajSistemi.Modeller;

namespace StajSistemi.Dogrulama.Kurallar
{
    // 6.3: Öğrenci panelde tarih aralığını ve haftalık çalışma günlerini seçer,
    // sistem iş gününü hesaplar ve belgedeki tarihler / gün sayısı ile karşılaştırır.
    public class StajTarihDogrulayici : IKuralDenetleyici
    {
        public string KuralAdi => "Staj Tarihi ve İş Günü Doğrulaması";

        // Tatil listesi tatiller.json ayar dosyasından gelir (TatilTakvimi)
        private readonly HashSet<DateTime> _resmiTatiller;

        public StajTarihDogrulayici(IEnumerable<DateTime> resmiTatiller)
        {
            _resmiTatiller = new HashSet<DateTime>(resmiTatiller.Select(t => t.Date));
        }

        // Eskiden ilk hatada return ediliyordu; artık bütün hatalar toplanıp birlikte raporlanır.
        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            var hatalar = new List<string>();

            // Tarihler belgeden okunamadıysa (taranmış belgede biçime uymayan değer) hata değil, elle kontrol
            var okunamayanTarihler = new List<string>();
            if (belge.OkunamadiMi("StajBaslamaTarihi")) okunamayanTarihler.Add("Staj başlama tarihi");
            if (belge.OkunamadiMi("StajBitisTarihi")) okunamayanTarihler.Add("Staj bitiş tarihi");
            if (okunamayanTarihler.Count > 0)
                return KuralSonucu.ElleKontrolSonucu(KuralAdi, okunamayanTarihler);

            bool belgeTarihleriVar = belge.BaslangicTarihi != default && belge.BitisTarihi != default;
            if (!belgeTarihleriVar)
            {
                hatalar.Add("Belgede staj başlama ve bitiş tarihleri okunamadı.");
                return KuralSonucu.HataliSonuc(KuralAdi, Birlestir(hatalar));
            }

            // 1) Evrak, staj başlangıcından en az 30 gün önce teslim edilmeli
            TimeSpan teslimFarki = belge.BaslangicTarihi.Date - belge.YuklemeTarihi.Date;
            if (teslimFarki.TotalDays < 30)
            {
                DateTime onerilenTeslim = belge.BaslangicTarihi.AddDays(-30);
                hatalar.Add($"Evrak, staj başlangıç tarihinden en az 30 gün önce teslim edilmelidir. Önerilen son teslim tarihi: {onerilenTeslim:dd.MM.yyyy}");
            }

            // 2) Başlangıç bitişten önce olmalı (değilse iş günü hesabı anlamsız)
            if (belge.BaslangicTarihi.Date >= belge.BitisTarihi.Date)
            {
                hatalar.Add("Staj başlangıç tarihi, bitiş tarihinden sonra veya aynı gün olamaz.");
                return KuralSonucu.HataliSonuc(KuralAdi, Birlestir(hatalar));
            }

            // 3) Öğrencinin panelde seçtiği tarihler belgedekilerle aynı olmalı
            if (belge.SecilenBaslangicTarihi.Date != belge.BaslangicTarihi.Date)
                hatalar.Add($"Panelde seçilen başlangıç tarihi ({belge.SecilenBaslangicTarihi:dd.MM.yyyy}) belgedeki staj başlama tarihiyle ({belge.BaslangicTarihi:dd.MM.yyyy}) uyuşmuyor.");

            if (belge.SecilenBitisTarihi.Date != belge.BitisTarihi.Date)
                hatalar.Add($"Panelde seçilen bitiş tarihi ({belge.SecilenBitisTarihi:dd.MM.yyyy}) belgedeki staj bitiş tarihiyle ({belge.BitisTarihi:dd.MM.yyyy}) uyuşmuyor.");

            // 4) Seçilen haftalık günlere ve tatil listesine göre iş günü hesaplanır
            var calismaGunleri = (belge.SecilenHaftalikGunler != null && belge.SecilenHaftalikGunler.Count > 0)
                ? belge.SecilenHaftalikGunler
                : new List<DayOfWeek> { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

            int hesaplananFiiliGun = 0;
            for (DateTime tarih = belge.BaslangicTarihi.Date; tarih <= belge.BitisTarihi.Date; tarih = tarih.AddDays(1))
            {
                if (calismaGunleri.Contains(tarih.DayOfWeek) && !_resmiTatiller.Contains(tarih))
                {
                    hesaplananFiiliGun++;
                }
            }

            // 5) Belgede yazan gün sayısı hesaplananla aynı olmalı
            bool gunSayisiOkunamadi = belge.OkunamadiMi("StajGunSayisi");
            if (gunSayisiOkunamadi) { }
            else if (belge.ToplamIsGunu <= 0)
                hatalar.Add($"Belgede staj gün sayısı yazılı değil (takvimden hesaplanan: {hesaplananFiiliGun} iş günü).");
            else if (belge.ToplamIsGunu != hesaplananFiiliGun)
                hatalar.Add($"Belgede beyan edilen ({belge.ToplamIsGunu} gün) ile takvimden hesaplanan ({hesaplananFiiliGun} gün) iş günü uyuşmuyor.");

            if (hatalar.Count > 0)
                return KuralSonucu.HataliSonuc(KuralAdi, Birlestir(hatalar));
            return gunSayisiOkunamadi
                ? KuralSonucu.ElleKontrolSonucu(KuralAdi, new[] { $"Staj gün sayısı (takvimden hesaplanan: {hesaplananFiiliGun} iş günü)" })
                : KuralSonucu.BasariliSonuc(KuralAdi);
        }

        private static string Birlestir(List<string> hatalar) =>
            string.Join("\n", hatalar.Select(h => "• " + h));
    }
}
