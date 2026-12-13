using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using StajSistemi.Modeller;

namespace StajSistemi.Dogrulama.Kurallar
{
    // 6.3 Öğretim yılı tutarlılığı: belgedeki öğretim yılı doğru biçimde mi
    // ve staj tarihleri bu öğretim yılının içinde mi?
    public class OgretimYiliDogrulayici : IKuralDenetleyici
    {
        public string KuralAdi => "Öğretim Yılı Tutarlılık Doğrulaması";

        // Örn: "2026-2027 Bahar" → 1. grup 2026, 2. grup 2027
        private static readonly Regex OgretimYiliBicimi = new(@"^(\d{4})-(\d{4}) (Güz|Bahar|Yaz)$");

        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            var hatalar = new List<string>();
            string metin = (belge.OgretimYili ?? "").Trim();

            if (belge.OkunamadiMi("OgretimYili"))
                return KuralSonucu.ElleKontrolSonucu(KuralAdi, new[] { "Öğretim yılı" });

            // Staj tarihleri okunamadıysa yalnızca biçim ve ardışıklık denetlenir
            bool tarihlerOkunamadi = belge.OkunamadiMi("StajBaslamaTarihi") || belge.OkunamadiMi("StajBitisTarihi");

            Match eslesme = OgretimYiliBicimi.Match(metin);
            if (!eslesme.Success)
            {
                // Biçim tutmazsa yıllar okunamaz; diğer kontroller yapılamaz
                hatalar.Add($"Öğretim yılı \"{metin}\" biçiminde olamaz. Doğru biçim: \"2026-2027 Bahar\" (dönem: Güz, Bahar veya Yaz).");
            }
            else
            {
                int birinciYil = int.Parse(eslesme.Groups[1].Value);
                int ikinciYil = int.Parse(eslesme.Groups[2].Value);

                if (ikinciYil != birinciYil + 1)
                {
                    // Yıllar ardışık değilse öğretim yılı aralığı tanımsızdır; tarih kontrolü yapılmaz
                    hatalar.Add($"Öğretim yılındaki yıllar ardışık olmalıdır ({birinciYil}-{birinciYil + 1} gibi).");
                }
                else if (!tarihlerOkunamadi)
                {
                    // Öğretim yılı 1 Eylül'de başlar, ertesi yılın 31 Ağustos'unda biter
                    DateTime yilBaslangici = new DateTime(birinciYil, 9, 1);
                    DateTime yilBitisi = new DateTime(ikinciYil, 8, 31);

                    if (belge.BaslangicTarihi.Date < yilBaslangici || belge.BaslangicTarihi.Date > yilBitisi)
                        hatalar.Add($"Staj başlangıç tarihi ({belge.BaslangicTarihi:dd.MM.yyyy}) {metin} öğretim yılının ({yilBaslangici:dd.MM.yyyy} - {yilBitisi:dd.MM.yyyy}) dışında.");

                    if (belge.BitisTarihi.Date < yilBaslangici || belge.BitisTarihi.Date > yilBitisi)
                        hatalar.Add($"Staj bitiş tarihi ({belge.BitisTarihi:dd.MM.yyyy}) {metin} öğretim yılının ({yilBaslangici:dd.MM.yyyy} - {yilBitisi:dd.MM.yyyy}) dışında.");
                }
            }

            if (hatalar.Count > 0)
                return KuralSonucu.HataliSonuc(KuralAdi, string.Join("\n", hatalar.Select(h => "• " + h)));

            return KuralSonucu.BasariliSonuc(KuralAdi);
        }
    }
}
