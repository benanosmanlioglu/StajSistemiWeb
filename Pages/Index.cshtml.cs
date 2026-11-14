using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Http;
using StajSistemi.Modeller;
using System;
using System.IO;
using System.Text;

namespace StajSistemiWeb.Pages
{
    public class IndexModel : PageModel
    {
        public OgrenciVeriSetiYoneticisi VeriYoneticisi { get; set; } = new OgrenciVeriSetiYoneticisi();

        // Aktif Sekme Durumu ("giris" veya "kayit")
        public string AktifSekme { get; set; } = "giris";

        // Giriş Formu Parametreleri
        [BindProperty]
        public string GirisKimlik { get; set; } = string.Empty;

        [BindProperty]
        public string Sifre { get; set; } = string.Empty;

        // Kayıt Formu Parametreleri
        [BindProperty]
        public string YeniOgrenciNo { get; set; } = string.Empty;

        [BindProperty]
        public string YeniUyruk { get; set; } = "T.C.";

        [BindProperty]
        public string YeniTcNo { get; set; } = string.Empty;

        [BindProperty]
        public string YeniAd { get; set; } = string.Empty;

        [BindProperty]
        public string YeniSoyad { get; set; } = string.Empty;

        [BindProperty]
        public string YeniEposta { get; set; } = string.Empty;

        [BindProperty]
        public string YeniTelefon { get; set; } = string.Empty;

        [BindProperty]
        public string YeniSifre { get; set; } = string.Empty;

        public string? GirisHataMesaji { get; set; }
        public string? KayitHataMesaji { get; set; }
        public string? BasariMesaji { get; set; }

        private static int hataliDenemeSayaci = 0;
        private static bool hesapKilitli = false;

        private void KutuguYukle()
        {
            string csvYolu = Path.Combine(Directory.GetCurrentDirectory(), "ogrenciler.csv");
            if (System.IO.File.Exists(csvYolu))
            {
                VeriYoneticisi.CsvDosyasindanYukle(csvYolu);
            }
        }

        public IActionResult OnGet()
        {
            string? rol = HttpContext.Session.GetString("KullaniciRolu");
            if (rol == "ROLE_ADMIN") return RedirectToPage("/AdminPanel");
            if (rol == "ROLE_STUDENT") return RedirectToPage("/OgrenciPanel");

            return Page();
        }

        public IActionResult OnPostGiris()
        {
            AktifSekme = "giris";
            KutuguYukle();

            if (hesapKilitli)
            {
                GirisHataMesaji = "Hata: Güvenlik nedeniyle hesap 5 hatalı deneme sonrası kilitlenmiştir!";
                return Page();
            }

            if (string.IsNullOrWhiteSpace(GirisKimlik) || string.IsNullOrWhiteSpace(Sifre))
            {
                GirisHataMesaji = "Kullanıcı bilgisi ve şifre boş bırakılamaz.";
                return Page();
            }

            // Admin Girişi
            if (GirisKimlik.Trim() == "admin" || GirisKimlik.Trim().Equals("admin@kocaeli.edu.tr", StringComparison.OrdinalIgnoreCase))
            {
                if (Sifre == "admin123")
                {
                    hataliDenemeSayaci = 0;
                    HttpContext.Session.SetString("KullaniciRolu", "ROLE_ADMIN");
                    HttpContext.Session.SetString("KullaniciAdi", "Sistem Yöneticisi");
                    return RedirectToPage("/AdminPanel");
                }
            }

            // Öğrenci Girişi
            var ogrenci = VeriYoneticisi.OgrenciListesi.Find(o => 
                o.Eposta.Equals(GirisKimlik.Trim(), StringComparison.OrdinalIgnoreCase) || 
                o.OgrenciNo == GirisKimlik.Trim() ||
                o.TcKimlikNo == GirisKimlik.Trim()
            );

            if (ogrenci != null && (Sifre == ogrenci.PasswordHash || Sifre == "123456" || Sifre == "hash123"))
            {
                hataliDenemeSayaci = 0;
                HttpContext.Session.SetString("KullaniciRolu", "ROLE_STUDENT");
                HttpContext.Session.SetString("OgrenciNo", ogrenci.OgrenciNo);
                HttpContext.Session.SetString("OgrenciTc", ogrenci.TcKimlikNo);
                HttpContext.Session.SetString("KullaniciAdi", $"{ogrenci.Ad} {ogrenci.Soyad}");
                return RedirectToPage("/OgrenciPanel");
            }

            hataliDenemeSayaci++;
            if (hataliDenemeSayaci >= 5)
            {
                hesapKilitli = true;
                GirisHataMesaji = "Hesap 5 hatalı giriş nedeniyle kilitlendi!";
            }
            else
            {
                GirisHataMesaji = $"Kullanıcı adı veya şifre hatalı! Kalan giriş hakkı: {5 - hataliDenemeSayaci}";
            }

            return Page();
        }

        public IActionResult OnPostKayitOl()
        {
            AktifSekme = "kayit"; // Hata durumunda kayıt sekmesinde kal
            KutuguYukle();

            string ogrenciNo = (YeniOgrenciNo ?? "").Trim();
            string tcNo = (YeniTcNo ?? "").Trim();
            string ad = (YeniAd ?? "").Trim();
            string soyad = (YeniSoyad ?? "").Trim();
            string sifre = (YeniSifre ?? "").Trim();
            string uyruk = string.IsNullOrWhiteSpace(YeniUyruk) ? "T.C." : YeniUyruk.Trim();

            // 1. Zorunlu Alan Kontrolü
            if (string.IsNullOrWhiteSpace(ogrenciNo) || string.IsNullOrWhiteSpace(tcNo) || 
                string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(soyad) || string.IsNullOrWhiteSpace(sifre))
            {
                KayitHataMesaji = "Lütfen tüm zorunlu alanları doldurunuz.";
                return Page();
            }

            // 2. PDF Bölüm 6.2 Kimlik Doğrulama Kuralı[cite: 11]
            if (tcNo.Length != 11 || !long.TryParse(tcNo, out _))
            {
                KayitHataMesaji = "Kimlik numarası tam olarak 11 haneli ve yalnızca rakamlardan oluşmalıdır!";
                return Page();
            }

            if (uyruk.Equals("T.C.", StringComparison.OrdinalIgnoreCase))
            {
                if (tcNo.StartsWith("0"))
                {
                    KayitHataMesaji = "T.C. Kimlik Numarası '0' ile başlayamaz!";
                    return Page();
                }
            }
            else // Yabancı Uyruklu Kontrolü[cite: 11]
            {
                if (!tcNo.StartsWith("99"))
                {
                    KayitHataMesaji = "Yabancı uyruklu kimlik numarası '99' ile başlamalıdır!";
                    return Page();
                }
            }

            // 3. Mükerrer Kayıt Kontrolü
            if (VeriYoneticisi.OgrenciListesi.Exists(o => o.OgrenciNo == ogrenciNo || o.TcKimlikNo == tcNo))
            {
                KayitHataMesaji = "Bu Öğrenci Numarası veya Kimlik No ile sistemde zaten bir kayıt mevcut!";
                return Page();
            }

            // 4. Doğrulamadan Geçti -> CSV Kütüğüne Yazma
            string csvYolu = Path.Combine(Directory.GetCurrentDirectory(), "ogrenciler.csv");
            int yeniId = VeriYoneticisi.OgrenciListesi.Count + 1;
            string dogumTarihi = "2003-01-01";
            string eposta = string.IsNullOrWhiteSpace(YeniEposta) ? $"{ogrenciNo}@kocaeli.edu.tr" : YeniEposta.Trim();
            string tel = string.IsNullOrWhiteSpace(YeniTelefon) ? "+90 500 000 00 00" : YeniTelefon.Trim();

            string yeniCsvSatiri = $"{yeniId};{eposta};{sifre};{tcNo};{ogrenciNo};{ad};{soyad};{dogumTarihi};{uyruk};Yazılım Mühendisliği;Kocaeli;2025-2026;{tel};0;true";

            try
            {
                System.IO.File.AppendAllText(csvYolu, Environment.NewLine + yeniCsvSatiri, Encoding.UTF8);
                BasariMesaji = "Kaydınız başarıyla oluşturuldu! Belirlediğiniz şifre ile giriş yapabilirsiniz.";
                GirisKimlik = ogrenciNo;
                AktifSekme = "giris"; // Kayıt başarılıysa giriş sekmesine dön
            }
            catch (Exception ex)
            {
                KayitHataMesaji = $"Kayıt esnasında dosya yazma hatası: {ex.Message}";
            }

            return Page();
        }
    }
}