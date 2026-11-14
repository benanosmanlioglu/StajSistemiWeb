using System;
using System.Collections.Generic;

namespace StajSistemi.Modeller
{
    public class Ogrenci : Kullanici
    {
        public string TcKimlikNo { get; private set; }
        public string OgrenciNo { get; private set; }
        public string Ad { get; private set; }
        public string Soyad { get; private set; }
        public string Uyruk { get; private set; }
        public string Bolum { get; private set; }
        public DateTime DogumTarihi { get; private set; }
        public string Adres { get; private set; }
        public string Telefon { get; private set; }
        public int TamamlananStajGunu { get; private set; }
        public bool SaglikSigortasiVarMi { get; private set; }
        public string Ek16TeslimYili { get; private set; }

        public List<Ek16Belgesi> YuklenenBelgeler { get; private set; }

        //yapıcı fonk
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
            bool saglikSigortasiVarMi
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
            this.SaglikSigortasiVarMi = saglikSigortasiVarMi;
            this.YuklenenBelgeler = new List<Ek16Belgesi>();
        }

        // Belge yükleme metodu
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

        // staj gununu artırma
         public void StajGunuEkle(int gunSayisi)
        {
            if (gunSayisi > 0)
            {
                this.TamamlananStajGunu += gunSayisi;
            }
        }
    }
}