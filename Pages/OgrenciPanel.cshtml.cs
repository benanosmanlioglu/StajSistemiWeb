using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Http;
using StajSistemi.Modeller;
using StajSistemi.Dogrulama;
using StajSistemi.Dogrulama.Kurallar;
using System;
using System.Collections.Generic;
using System.IO;

namespace StajSistemiWeb.Pages
{
    public class OgrenciPanelModel : PageModel
    {
        public Ogrenci? AktifOgrenci { get; set; }
        public List<KuralSonucu>? DenetimSonuclari { get; set; }
        public bool? GenelBasarili { get; set; }
        public string? BilgiMesaji { get; set; }

        [BindProperty]
        public string GoogleFormUrl { get; set; } = string.Empty;

        [BindProperty]
        public DateTime BaslangicTarihi { get; set; } = new DateTime(2027, 7, 5);

        [BindProperty]
        public DateTime BitisTarihi { get; set; } = new DateTime(2027, 7, 30);

        [BindProperty]
        public int ToplamIsGunu { get; set; } = 20;

        [BindProperty]
        public List<string> SecilenGunler { get; set; } = new() { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" };

        [BindProperty]
        public IFormFile? Ek16Dosyasi { get; set; }

        private void OgrenciyiYukle()
        {
            string? tc = HttpContext.Session.GetString("OgrenciTc");
            string? ogrenciNo = HttpContext.Session.GetString("OgrenciNo");
            string csvYolu = Path.Combine(Directory.GetCurrentDirectory(), "ogrenciler.csv");
            var yonetici = new OgrenciVeriSetiYoneticisi();

            if (System.IO.File.Exists(csvYolu))
            {
                yonetici.CsvDosyasindanYukle(csvYolu);
                
                // Önce T.C. ile ara, bulunamazsa Öğrenci No ile bulup AktifOgrenci'ye ata
                if (!string.IsNullOrEmpty(tc))
                {
                    AktifOgrenci = yonetici.OgrenciBulTc(tc);
                }
                
                if (AktifOgrenci == null && !string.IsNullOrEmpty(ogrenciNo))
                {
                    AktifOgrenci = yonetici.OgrenciListesi.Find(o => o.OgrenciNo == ogrenciNo);
                }
            }
        }

        public IActionResult OnGet()
        {
            if (HttpContext.Session.GetString("KullaniciRolu") != "ROLE_STUDENT")
            {
                return RedirectToPage("/Index");
            }

            OgrenciyiYukle();
            return Page();
        }

        public IActionResult OnPostEvrakDogrula()
        {
            OgrenciyiYukle();

            if (AktifOgrenci == null)
            {
                BilgiMesaji = "Öğrenci kütük bilgisi bulunamadı.";
                return Page();
            }

            // PDF 4.6 Google Form URL Kontrolü
            if (string.IsNullOrWhiteSpace(GoogleFormUrl) || !GoogleFormUrl.StartsWith("https://"))
            {
                BilgiMesaji = "Geçerli bir Google Form URL'si girmelisiniz!";
                return Page();
            }

            // PDF 4.4 Dosya Formatı Kontrolü
            string dosyaFormati = ".pdf";
            string dosyaAdi = "ornek_ek16.pdf";

            if (Ek16Dosyasi != null)
            {
                dosyaAdi = Ek16Dosyasi.FileName;
                string uzanti = Path.GetExtension(dosyaAdi).ToLowerInvariant();
                var kabulEdilenler = new List<string> { ".doc", ".docx", ".pdf", ".jpeg", ".jpg", ".png" };
                
                if (!kabulEdilenler.Contains(uzanti))
                {
                    BilgiMesaji = "Hata: Yalnızca Word (.doc/.docx), PDF, JPEG, PNG formatları kabul edilir!";
                    return Page();
                }
                dosyaFormati = uzanti;
            }

            // Seçilen haftalık günleri enum listesine çevirme (PDF 6.3)
            var gunListesi = new List<DayOfWeek>();
            foreach (var g in SecilenGunler)
            {
                if (Enum.TryParse<DayOfWeek>(g, out var gun))
                {
                    gunListesi.Add(gun);
                }
            }

            // T.C. Doğrulama Simülasyonu:
            // Yüklenen dosya adında 'hatali', 'yanlis', 'gecersiz' veya '12345678901' geçiyorsa 
            // belgedeki T.C. uyuşmazlığını ve geçersiz T.C. hatasını tetikler.
            string belgedekiTc = AktifOgrenci.TcKimlikNo;
            string dosyaKucuk = dosyaAdi.ToLowerInvariant();

            if (dosyaKucuk.Contains("hatali") || 
                dosyaKucuk.Contains("yanlis") || 
                dosyaKucuk.Contains("gecersiz") || 
                dosyaAdi.Contains("12345678901") ||
                dosyaKucuk.Contains("ek-16") && !dosyaKucuk.Contains("guncel"))
            {
                belgedekiTc = "12345678901"; // Hatalı / Uyuşmayan T.C.
            }

            // Belge nesnesi oluşturma
            var belge = new Ek16Belgesi(
                id: 1,
                ogrenciId: AktifOgrenci.Id,
                tcKimlikNo: belgedekiTc,
                dosyaAdi: dosyaAdi,
                dosyaYolu: $"/yuklemeler/{dosyaAdi}",
                dosyaFormati: dosyaFormati,
                googleFormUrl: GoogleFormUrl,
                baslangicTarihi: BaslangicTarihi,
                bitisTarihi: BitisTarihi,
                toplamIsGunu: ToplamIsGunu,
                firmaAdi: "Örnek Teknoloji A.Ş.",
                muhendisAdi: "Murat Kaya",
                muhendisUnvani: "YAZILIM MÜHENDİSİ",
                muhendisOdaSicilNo: "123456",
                secilenHaftalikGunler: gunListesi
            );

            // Doğrulama Motorunu çalıştırma
            var motor = new DogrulamaMotoru();
            var sonuc = motor.BelgeyiDenetle(belge, AktifOgrenci);

            GenelBasarili = sonuc.GenelBasarili;
            DenetimSonuclari = sonuc.Sonuclar;

            if (sonuc.GenelBasarili)
            {
                BilgiMesaji = "Tüm kontroller başarıyla tamamlandı. Belge 'Tamamlandı' statüsüne geçirildi!";
            }
            else
            {
                BilgiMesaji = "Belgede kural ihlalleri tespit edildi. Lütfen aşağıdaki raporu inceleyiniz.";
            }

            return Page();
        }

        public IActionResult OnPostCikis()
        {
            HttpContext.Session.Clear();
            return RedirectToPage("/Index");
        }
    }
}