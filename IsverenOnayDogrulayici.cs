using System;
using System.Collections.Generic;
using System.Linq;
using StajSistemi.Modeller;

namespace StajSistemi.Dogrulama.Kurallar
{
    // Eski adı MuhendisUnvanDogrulayici idi. Resmi Ek-16'da mühendis unvanı ve oda sicil no
    // bulunmadığı için bu kontroller kaldırıldı; isterler 6.5'e göre yalnızca işveren onayı,
    // onay kısımlarının durumu ve iş yerindeki mühendis sayısı denetlenir.
    public class IsverenOnayDogrulayici : IKuralDenetleyici
    {
        public string KuralAdi => "İşveren Onayı ve Mühendis Sayısı Doğrulaması";

        // 6.5: 5'ten az mühendis varsa mühendisin mezun olduğu bölüm sorulur
        public const int BolumSorulacakMuhendisSiniri = 5;

        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            var hatalar = new List<string>();
            var elleKontrol = new List<string>(); // belgeden okunamayan alanlar: hata değil

            if (belge.OkunamadiMi("KaseImza"))
                elleKontrol.Add("İmza / kaşe");
            else if (!belge.KaseVeImzaVarMi)
                hatalar.Add("İşveren onay kısmı (kaşe ve imza) eksiktir.");

            if (belge.OkunamadiMi("OgrenciOnayi"))
                elleKontrol.Add("Öğrenci onayı");
            else if (belge.OgrenciOnayVarMi)
                hatalar.Add("Evrak teslim aşamasında öğrenci onay kısmı boş olmalıdır.");

            if (belge.OkunamadiMi("DanismanOnayi"))
                elleKontrol.Add("Staj danışmanı onayı");
            else if (belge.DanismanOnayVarMi)
                hatalar.Add("Evrak teslim aşamasında staj danışmanı onay kısmı boş olmalıdır.");

            if (belge.OkunamadiMi("MuhendisSayisi"))
                elleKontrol.Add("Mühendis sayısı");
            else if (belge.IsyerindekiMuhendisSayisi == null)
                hatalar.Add("Belgede iş yerindeki mühendis sayısı yazılı değil veya okunamadı.");
            else if (belge.IsyerindekiMuhendisSayisi < 1)
                hatalar.Add("İş yerinde en az 1 mühendis bulunmalıdır.");

            if (hatalar.Count > 0)
                return KuralSonucu.HataliSonuc(KuralAdi, string.Join("\n", hatalar.Select(h => "• " + h)));

            if (elleKontrol.Count > 0)
                return KuralSonucu.ElleKontrolSonucu(KuralAdi, elleKontrol);

            // Hata yoksa uyarı kontrolü: 5'ten az mühendis varsa bölüm bilgisi istenir
            if (belge.IsyerindekiMuhendisSayisi < BolumSorulacakMuhendisSiniri && string.IsNullOrWhiteSpace(belge.MuhendisBolumu))
            {
                return KuralSonucu.UyariSonucu(KuralAdi,
                    "İş yerindeki mühendis sayısı 5'in altındadır. Lütfen mühendisin mezun olduğu lisans bölümünü belirtiniz.");
            }

            return KuralSonucu.BasariliSonuc(KuralAdi);
        }
    }
}
