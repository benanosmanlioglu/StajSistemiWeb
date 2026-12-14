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

        // Belgede olmayan ya da okunamayan staj tarihi bu kuralda hata sayılmaz (Staj Tarihi kuralı zaten raporlar)
        public const string TarihlerYokNotu = "Staj tarihleri belgede olmadığı için kontrol edilemedi.";

        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            var hatalar = new List<string>();
            string metin = (belge.OgretimYili ?? "").Trim();

            if (belge.OkunamadiMi("OgretimYili"))
                return KuralSonucu.ElleKontrolSonucu(KuralAdi, new[] { "Öğretim yılı" });

            // Staj tarihi belgede yoksa (varsayılan değerde kalmışsa) ya da okunamadıysa o tarih denetlenmez;
            // eksik tarih Staj Tarihi kuralında raporlandığı için burada yalnızca bilgi notu gösterilir
            bool baslangicVar = belge.BaslangicTarihi != default && !belge.OkunamadiMi("StajBaslamaTarihi");
            bool bitisVar = belge.BitisTarihi != default && !belge.OkunamadiMi("StajBitisTarihi");
            bool tarihNotu = false;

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
                else
                {
                    // Öğretim yılı 1 Eylül'de başlar, ertesi yılın 31 Ağustos'unda biter
                    DateTime yilBaslangici = new DateTime(birinciYil, 9, 1);
                    DateTime yilBitisi = new DateTime(ikinciYil, 8, 31);
                    tarihNotu = !baslangicVar || !bitisVar;

                    if (baslangicVar && (belge.BaslangicTarihi.Date < yilBaslangici || belge.BaslangicTarihi.Date > yilBitisi))
                        hatalar.Add($"Staj başlangıç tarihi ({belge.BaslangicTarihi:dd.MM.yyyy}) {metin} öğretim yılının ({yilBaslangici:dd.MM.yyyy} - {yilBitisi:dd.MM.yyyy}) dışında.");

                    if (bitisVar && (belge.BitisTarihi.Date < yilBaslangici || belge.BitisTarihi.Date > yilBitisi))
                        hatalar.Add($"Staj bitiş tarihi ({belge.BitisTarihi:dd.MM.yyyy}) {metin} öğretim yılının ({yilBaslangici:dd.MM.yyyy} - {yilBitisi:dd.MM.yyyy}) dışında.");
                }
            }

            var bilgiNotlari = tarihNotu ? new List<string> { "Bilgi: " + TarihlerYokNotu } : new List<string>();
            if (hatalar.Count > 0)
                return KuralSonucu.HataliSonuc(KuralAdi, string.Join("\n", hatalar.Concat(bilgiNotlari).Select(h => "• " + h)));

            return bilgiNotlari.Count > 0
                ? KuralSonucu.UyariSonucu(KuralAdi, string.Join("\n", bilgiNotlari.Select(b => "• " + b)))
                : KuralSonucu.BasariliSonuc(KuralAdi);
        }
    }
}
