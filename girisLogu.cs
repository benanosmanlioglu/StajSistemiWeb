using System;

namespace StajSistemi.Modeller
{
    // Her giriş denemesinin (başarılı / başarısız) kaydını tutan tablo modeli.
    // Bu sınıf sadece tablonun yapısını tanımlar; kayıt yazma mantığı ayrı yazılacak.
    public class GirisLogu
    {
        public int Id { get; set; }

        // Giriş yapan kullanıcı bulunduysa onun Id'si, bulunamadıysa null
        public int? KullaniciId { get; set; }

        // Giriş ekranına yazılan kimlik (e-posta / öğrenci no)
        public string GirilenKimlik { get; set; } = string.Empty;

        public bool Basarili { get; set; }

        public string? IpAdresi { get; set; }

        public string? Aciklama { get; set; }

        public DateTime Zaman { get; set; } = DateTime.Now;
    }
}
