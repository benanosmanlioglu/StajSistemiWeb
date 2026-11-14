using System;

    // Öğrencinin staj yapacağı kurumun resmi kimlik, sektör, 
    // adres ve yetkili iletişim bilgilerini tutan model sınıfıdır.
    
    
    
namespace StajSistemi.Modeller
{
    
    public class FirmaBilgisi
    {
        // Temel Kurum Bilgileri
        public int Id { get; private set; }
        public string FirmaAdi { get; private set; }
        public string VergiNo { get; private set; }
        public string Sektor { get; private set; }

        // İletişim ve Lokasyon Bilgileri
        public string Adres { get; private set; }
        public string Telefon { get; private set; }
        public string Eposta { get; private set; }

        // Firma Tarafındaki Yetkili Kişi
        public string YetkiliKisiAdi { get; private set; }
        public string YetkiliGorevi { get; private set; }

        // Kurucu Metot (Constructor)
        public FirmaBilgisi(
            int id,
            string firmaAdi,
            string vergiNo,
            string sektor,
            string adres,
            string telefon,
            string eposta,
            string yetkiliKisiAdi,
            string yetkiliGorevi
        )
        {
            this.Id = id;
            this.FirmaAdi = firmaAdi;
            this.VergiNo = vergiNo;
            this.Sektor = sektor;
            this.Adres = adres;
            this.Telefon = telefon;
            this.Eposta = eposta;
            this.YetkiliKisiAdi = yetkiliKisiAdi;
            this.YetkiliGorevi = yetkiliGorevi;
        }

        // İletişim bilgilerini güncelleme metodu
        public void IletisimBilgileriniGuncelle(string yeniAdres, string yeniTelefon, string yeniEposta)
        {
            if (!string.IsNullOrWhiteSpace(yeniAdres)) this.Adres = yeniAdres;
            if (!string.IsNullOrWhiteSpace(yeniTelefon)) this.Telefon = yeniTelefon;
            if (!string.IsNullOrWhiteSpace(yeniEposta)) this.Eposta = yeniEposta;
        }

        // Vergi numarasının 10 haneli standart formatta olup olmadığını denetleyen yardımcı kural
        public bool VergiNoGecerliMi()
        {
            if (string.IsNullOrWhiteSpace(this.VergiNo)) return false;
            return this.VergiNo.Length == 10 && long.TryParse(this.VergiNo, out _);
        }
    }
}