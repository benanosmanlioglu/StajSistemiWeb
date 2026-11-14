using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using StajSistemi.Modeller;

namespace StajSistemi.Dogrulama.Kurallar
{
    public class MuhendisUnvanDogrulayici : IKuralDenetleyici
    {
        public string KuralAdi => "Yetkili Mühendis ve Onay Alanları Doğrulaması";

        // Geçerli mühendislik unvanları / bölümleri
        private readonly List<string> _gecerliUnvanlar = new()
        {
            "YAZILIM MÜHENDİSİ",
            "BİLGİSAYAR MÜHENDİSİ",
            "BİLİŞİM SİSTEMLERİ MÜHENDİSİ",
            "ELEKTRİK ELEKTRONİK MÜHENDİSİ"
        };

        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            // 1. KONTROL: İşveren kaşe ve imza durumu (Zorunlu)
            if (!belge.KaseVeImzaVarMi)
            {
                return KuralSonucu.HataliSonuc(KuralAdi, "İşveren onay kısmı (kaşe ve imza) eksiktir.");
            }

            // 2. KONTROL: Öğrenci ve Danışman onay kısımları boş olmalıdır
            if (belge.OgrenciOnayVarMi)
            {
                return KuralSonucu.HataliSonuc(KuralAdi, "Evrak teslim aşamasında öğrenci onay kısmı boş olmalıdır.");
            }

            if (belge.DanismanOnayVarMi)
            {
                return KuralSonucu.HataliSonuc(KuralAdi, "Evrak teslim aşamasında staj danışmanı onay kısmı boş olmalıdır.");
            }

            // 3. KONTROL: Mühendis Unvanı Kontrolü
            if (string.IsNullOrWhiteSpace(belge.MuhendisUnvani))
            {
                return KuralSonucu.HataliSonuc(KuralAdi, "Yetkili mühendis unvan bilgisi boş bırakılamaz.");
            }

            bool unvanGecerli = _gecerliUnvanlar.Exists(u => 
                belge.MuhendisUnvani.Trim().ToUpper().Contains(u));

            if (!unvanGecerli)
            {
                return KuralSonucu.HataliSonuc(KuralAdi, 
                    $"Yetkili mühendisin unvanı uygun değildir. Kabul edilen unvanlar: Bilgisayar, Yazılım veya Bilişim Mühendisliği türevleridir.");
            }

            // 4. KONTROL: Oda Sicil No Formatı (Boş olamaz ve belirli uzunlukta rakamlardan oluşmalı)
            if (string.IsNullOrWhiteSpace(belge.MuhendisOdaSicilNo) || 
                !Regex.IsMatch(belge.MuhendisOdaSicilNo.Trim(), @"^\d{4,8}$"))
            {
                return KuralSonucu.HataliSonuc(KuralAdi, "Mühendis Oda Sicil Numarası 4-8 haneli rakamlardan oluşmalıdır.");
            }

            // 5. KONTROL: Mühendis Sayısı Kuralı
            if (belge.IsyerindekiMuhendisSayisi < 1)
            {
                return KuralSonucu.HataliSonuc(KuralAdi, "İş yerinde en az 1 mühendis bulunmalıdır.");
            }

            // Mühendis sayısı 5'in altındaysa uyarı kutucuğu gösterilir
            if (belge.IsyerindekiMuhendisSayisi < 5)
            {
                if (string.IsNullOrWhiteSpace(belge.MuhendisBolumu))
                {
                    return KuralSonucu.UyariSonucu(KuralAdi, 
                        "İş yerindeki mühendis sayısı 5'in altındadır. Lütfen mühendisin mezun olduğu lisans bölümünü belirtiniz.");
                }
            }

            return KuralSonucu.BasariliSonuc(KuralAdi);
        }
    }
}