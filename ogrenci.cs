using System;
using System.Collections.Generic;

namespace StajSistemi.Modeller
{
    public class Ogrenci : Kullanici
    {
        public string TcKimlikNo { get; private set; } = string.Empty;
        public string OgrenciNo { get; private set; } = string.Empty;
        public string Ad { get; private set; } = string.Empty;
        public string Soyad { get; private set; } = string.Empty;
        public string Uyruk { get; private set; } = string.Empty;
        public string Bolum { get; private set; } = string.Empty;
        public DateTime DogumTarihi { get; private set; }
        public string Adres { get; private set; } = string.Empty;
        public string Telefon { get; private set; } = string.Empty;
        public int TamamlananStajGunu { get; private set; }
        // Resmi Ek-16'daki sağlık yardım statüsü (1-6)
        public int SaglikYardimStatusu { get; private set; }
        public string Ek16TeslimYili { get; private set; } = string.Empty;

        public List<Ek16Belgesi> YuklenenBelgeler { get; private set; } = new();

        // EF Core için: dışarıdan çağrılmaz, sadece veritabanından nesne oluşturulurken kullanılır.
        private Ogrenci() { }

        public Ogrenci(
            int id,
            string eposta,
            string parolaOzeti,
            string tcKimlikNo,
            string ogrenciNo,
            string ad,
            string soyad,
            string uyruk,
            string bolum,
            DateTime dogumTarihi,
            string adres,
            string telefon,
            string ek16TeslimYili,
            int tamamlananStajGunu,
            int saglikYardimStatusu
        ) : base(id, eposta, parolaOzeti, "Ogrenci")
        {
            this.TcKimlikNo = tcKimlikNo;
            this.OgrenciNo = ogrenciNo;
            this.Ad = ad;
            this.Soyad = soyad;
            this.Uyruk = uyruk;
            this.Bolum = bolum;
            this.DogumTarihi = dogumTarihi;
            this.Adres = adres;
            this.Telefon = telefon;
            this.Ek16TeslimYili = ek16TeslimYili;
            this.TamamlananStajGunu = tamamlananStajGunu; 
            this.SaglikYardimStatusu = saglikYardimStatusu;
            this.YuklenenBelgeler = new List<Ek16Belgesi>();
        }

       
        public void BelgeYukle(Ek16Belgesi yeniBelge)
        {
            if (this.KilitliMi)
            {
                Console.WriteLine("Hesabınız kilitli olduğu için yeni belge yükleyemezsiniz.");
                return;
            }

            if (yeniBelge != null)
            {
                this.YuklenenBelgeler.Add(yeniBelge);
                Console.WriteLine($"{yeniBelge.DosyaAdi} başarıyla yüklendi.");
            }
        }

       
         public void StajGunuEkle(int gunSayisi)
        {
            if (gunSayisi > 0)
            {
                this.TamamlananStajGunu += gunSayisi;
            }
        }
    }
}