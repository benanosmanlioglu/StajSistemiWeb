using System;

namespace StajSistemi.Modeller
{
    
    
    
    
    public class Ek17Belgesi
    {
        public string BelgeId { get; set; }
        public string OgrenciNo { get; set; }
        public string OgrenciAdSoyad { get; set; }
        public string TCKimlikNo { get; set; }
        public string Bolum { get; set; }
        public string FirmaAdi { get; set; }
        public DateTime StajBaslangicTarihi { get; set; }
        public DateTime StajBitisTarihi { get; set; }
        public int KabulEdilenGunSayisi { get; set; }
        public DateTime UretimTarihi { get; set; }
        public string UretilenDosyaYolu { get; set; }

        public Ek17Belgesi()
        {
            BelgeId = Guid.NewGuid().ToString("N");
            UretimTarihi = DateTime.Now;
        }

        public Ek17Belgesi(Ek16Belgesi ek16, Ogrenci ogrenci, FirmaBilgisi firma) : this()
        {
            OgrenciNo = ogrenci.OgrenciNo;
            OgrenciAdSoyad = $"{ogrenci.Ad} {ogrenci.Soyad}".Trim();
            TCKimlikNo = ogrenci.TcKimlikNo;
            Bolum = ogrenci.Bolum ?? "Yazılım Mühendisliği";
            FirmaAdi = firma?.FirmaAdi ?? "Belirtilmedi";
            StajBaslangicTarihi = ek16.BaslangicTarihi;
            StajBitisTarihi = ek16.BitisTarihi;
            KabulEdilenGunSayisi = ek16.ToplamIsGunu;
        }
    }
}