using System;
using System.Collections.Generic;
using System.Linq;
using StajSistemi.Modeller;

namespace StajSistemi.Dogrulama.Kurallar
{
    // Öğrencinin Ek-16 yüklerken girdiği staj bilgileri (beyan) belgeden okunanlarla karşılaştırılır:
    // firma adı, öğretim yılı, yurt dışı stajı (E/H), ücret (E/H) ve iş yerindeki mühendis sayısı (6.5).
    // Tarih aralığı ve haftalık günler ayrı kurallarda denetlenir (StajTarih, HaftaSonu).
    // 4.3 ile aynı toleranslar: belge OCR ile okunduysa 1-2 karakterlik fark "elle kontrol gerekli" uyarısıdır,
    // belgeden okunamayan alan hata değil elle kontrol sayılır. Beyanı boş olan alan karşılaştırılmaz.
    public class OgrenciBeyaniKarsilastirmaDogrulayici : IKuralDenetleyici
    {
        public string KuralAdi => "Staj Bilgileri - Öğrenci Beyanı Karşılaştırması";

        private const string KaynakAdi = "beyanınızda";

        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            var hatalar = new List<string>();
            var elleKontrol = new List<string>(); // belgeden okunamayan alanlar: hata değil
            var ocrSupheli = new List<string>();  // OCR ile okunup beyandan 1-2 karakter farklı alanlar: hata değil
            bool ocr = belge.GoruntudenOkunduMu;

            bool Okunamadi(string anahtar, string alanAdi)
            {
                if (!belge.OkunamadiMi(anahtar)) return false;
                elleKontrol.Add(alanAdi);
                return true;
            }

            void Karsilastir(string alanAdi, string? belgedeki, string beyan, Func<string, string> normallestir) =>
                AlanKarsilastirici.MetinKarsilastir(hatalar, ocr ? ocrSupheli : null, alanAdi, belgedeki, beyan, normallestir, KaynakAdi);

            if (belge.BeyanFirmaAdi.Length > 0 && !Okunamadi("FirmaAdi", "Firma adı"))
                Karsilastir("Firma adı", belge.FirmaAdi, belge.BeyanFirmaAdi, AlanKarsilastirici.FirmaAdiniNormallestir);

            if (belge.BeyanOgretimYili.Length > 0 && !Okunamadi("OgretimYili", "Öğretim yılı"))
                Karsilastir("Öğretim yılı", belge.OgretimYili, belge.BeyanOgretimYili, AlanKarsilastirici.MetniNormallestir);

            EvetHayirKarsilastir("Yurt dışı stajı (E/H)", "YurtdisiStaji", belge.YurtdisiStajiMi, belge.BeyanYurtdisiStajiMi);
            EvetHayirKarsilastir("Ücret alıyor mu (E/H)", "UcretAliyor", belge.UcretAliyorMu, belge.BeyanUcretAliyorMu);

            // Mühendis sayısı belgede boşsa hata İşveren Onayı kuralında verilir; burada tekrar edilmez.
            // OCR'da sayı da metin gibi karşılaştırılır (doğum tarihindeki gibi): "12" / "13" → elle kontrol.
            if (belge.BeyanMuhendisSayisi is int beyanSayi && !Okunamadi("MuhendisSayisi", "Mühendis sayısı")
                && belge.IsyerindekiMuhendisSayisi is int belgeSayi && belgeSayi != beyanSayi)
            {
                if (ocr)
                    Karsilastir("Mühendis sayısı", belgeSayi.ToString(), beyanSayi.ToString(), AlanKarsilastirici.Kirp);
                else
                    hatalar.Add($"Mühendis sayısı: belgede {belgeSayi}, {KaynakAdi} {beyanSayi}.");
            }

            var uyarilar = new List<string>();
            if (elleKontrol.Count > 0)
                uyarilar.Add("Elle kontrol gerekli (belgeden okunamadı): " + string.Join(", ", elleKontrol) + ".");
            uyarilar.AddRange(ocrSupheli);

            if (hatalar.Count > 0)
                return KuralSonucu.HataliSonuc(KuralAdi, string.Join("\n", hatalar.Concat(uyarilar).Select(h => "• " + h)));
            if (uyarilar.Count == 0)
                return KuralSonucu.BasariliSonuc(KuralAdi);

            var sonuc = KuralSonucu.UyariSonucu(KuralAdi, string.Join("\n", uyarilar.Select(u => "• " + u)));
            sonuc.ElleKontrolGerekli = true;
            return sonuc;

            // E/H alanı: işaretler birebir aynı olmalı
            void EvetHayirKarsilastir(string alanAdi, string anahtar, bool? belgedeki, bool? beyan)
            {
                if (beyan == null || Okunamadi(anahtar, alanAdi)) return;
                if (belgedeki == null)
                    hatalar.Add($"{alanAdi}: belgede işaretlenmemiş, {KaynakAdi} \"{EH(beyan)}\".");
                else if (belgedeki != beyan)
                    hatalar.Add($"{alanAdi}: belgede \"{EH(belgedeki)}\", {KaynakAdi} \"{EH(beyan)}\".");
            }
        }

        private static string EH(bool? deger) => deger == true ? "E" : "H";
    }
}
