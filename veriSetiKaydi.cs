using System;

namespace StajSistemi.Modeller
{
    // Admin'in yüklediği öğrenci veri setinin (CSV) bir satırı. Hesap değildir: şifresi yoktur, giriş yapılamaz.
    // Admin arayüzünde Ek-16'dan okunan bilgiler bu kayıtla karşılaştırılır (öğrenci no ya da TC ile eşleşen).
    public class VeriSetiKaydi
    {
        public int Id { get; set; }
        public string OgrenciNo { get; set; } = string.Empty;
        public string TcKimlikNo { get; set; } = string.Empty;
        public string Uyruk { get; set; } = string.Empty;
        public string Ad { get; set; } = string.Empty;
        public string Soyad { get; set; } = string.Empty;
        public string Bolum { get; set; } = string.Empty;
        public DateTime DogumTarihi { get; set; }
        public string Eposta { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public string Adres { get; set; } = string.Empty;
        public string Ek16TeslimYili { get; set; } = string.Empty;
        public int TamamlananStajGunu { get; set; }
        // Resmi Ek-16'daki sağlık yardım statüsü (1-6)
        public int SaglikYardimStatusu { get; set; }

        // Kaydın veri setinden en son yüklendiği (eklendiği ya da güncellendiği) zaman
        public DateTime YuklenmeZamani { get; set; } = DateTime.Now;

        // Aynı öğrenci no ile yeniden yüklenen satır kaydı günceller (öğrenci no değişmez)
        public void Guncelle(VeriSetiKaydi yeni)
        {
            TcKimlikNo = yeni.TcKimlikNo;
            Uyruk = yeni.Uyruk;
            Ad = yeni.Ad;
            Soyad = yeni.Soyad;
            Bolum = yeni.Bolum;
            DogumTarihi = yeni.DogumTarihi;
            Eposta = yeni.Eposta;
            Telefon = yeni.Telefon;
            Adres = yeni.Adres;
            Ek16TeslimYili = yeni.Ek16TeslimYili;
            TamamlananStajGunu = yeni.TamamlananStajGunu;
            SaglikYardimStatusu = yeni.SaglikYardimStatusu;
            YuklenmeZamani = DateTime.Now;
        }
    }
}
