using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Http;
using StajSistemi.Modeller;
using System;
using System.Collections.Generic;
using System.IO;

namespace StajSistemiWeb.Pages
{
    public class AdminPanelModel : PageModel
    {
        public OgrenciVeriSetiYoneticisi VeriYoneticisi { get; set; } = new OgrenciVeriSetiYoneticisi();
        public string? BilgiMesaji { get; set; }

        // Statüleri dinamik tutan hafıza tablosu (Sayfa yenilense de silinme/sıfırlanma durumunu korur)
        public static Dictionary<string, string> BelgeDurumlari { get; set; } = new()
        {
            { "220101001", "Tamamlandı" } // Başlangıçta Ahmet Yılmaz onaylı
        };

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
            if (HttpContext.Session.GetString("KullaniciRolu") != "ROLE_ADMIN")
            {
                return RedirectToPage("/Index");
            }

            KutuguYukle();
            return Page();
        }

        // Hoca Madde 3: Admin Belge Durumunu Değiştirebilir (Kilidi Açar)
        public IActionResult OnPostDurumGuncelle(string ogrenciNo, string yeniDurum)
        {
            if (HttpContext.Session.GetString("KullaniciRolu") != "ROLE_ADMIN")
            {
                return RedirectToPage("/Index");
            }

            KutuguYukle();
            BelgeDurumlari[ogrenciNo] = yeniDurum;

            var ogrenci = VeriYoneticisi.OgrenciListesi.Find(o => o.OgrenciNo == ogrenciNo);
            string adSoyad = ogrenci != null ? $"{ogrenci.Ad} {ogrenci.Soyad}" : ogrenciNo;
            
            BilgiMesaji = $"{adSoyad} isimli öğrencinin belge durumu '{yeniDurum}' olarak güncellendi. Öğrencinin paneli açıldı.";
            return Page();
        }

        // Hoca Madde 3: Admin Tamamlanmış Belgeyi Silebilir
        public IActionResult OnPostBelgeSil(string ogrenciNo)
        {
            if (HttpContext.Session.GetString("KullaniciRolu") != "ROLE_ADMIN")
            {
                return RedirectToPage("/Index");
            }

            KutuguYukle();
            BelgeDurumlari[ogrenciNo] = "Silindi";

            var ogrenci = VeriYoneticisi.OgrenciListesi.Find(o => o.OgrenciNo == ogrenciNo);
            string adSoyad = ogrenci != null ? $"{ogrenci.Ad} {ogrenci.Soyad}" : ogrenciNo;

            BilgiMesaji = $"{adSoyad} isimli öğrencinin teslim ettiği Ek-16 staj belgesi sistemden tamamen silindi.";
            return Page();
        }

        public IActionResult OnPostCikis()
        {
            HttpContext.Session.Clear();
            return RedirectToPage("/Index");
        }
    }
}