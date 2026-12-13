using System;
using System.ComponentModel.DataAnnotations;
using StajSistemi.Dogrulama.Kurallar;

namespace StajSistemi.Modeller
{
    public class DogrulamaKaydi
    {
        [Key]
        public int Id { get; set; }

        
        public int BelgeId { get; set; }

        
        public string OgrenciNo { get; set; } = string.Empty;

        
        public string KuralAdi { get; set; } = string.Empty;

        
        public bool Basarili { get; set; }


        public string? HataMesaji { get; set; }

        
        public string? UyariMesaji { get; set; }

        // Kural alanı kesin denetleyemedi (okunamadı / OCR şüphesi): admin elle kontrol etmeli
        public bool ElleKontrolGerekli { get; set; }

        
        public DateTime DenetimZamani { get; set; } = DateTime.Now;

        
        public DogrulamaKaydi() { }

        
        public DogrulamaKaydi(int belgeId, string ogrenciNo, KuralSonucu sonuc)
        {
            BelgeId = belgeId;
            OgrenciNo = ogrenciNo;
            KuralAdi = sonuc.KuralAdi;
            Basarili = sonuc.Basarili;
            HataMesaji = sonuc.HataMesaji;
            UyariMesaji = sonuc.UyariMesaji;
            ElleKontrolGerekli = sonuc.ElleKontrolGerekli;
            DenetimZamani = sonuc.DenetimZamani;
        }
    }
}