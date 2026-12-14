using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using StajSistemi.Modeller;
using StajSistemi.Servisler;
using StajSistemi.Veri;
using System;

namespace StajSistemiWeb.Pages
{
    public class IndexModel : PageModel
    {
        private readonly StajDbContext _db;

        public IndexModel(StajDbContext db)
        {
            _db = db;
        }

        [BindProperty]
        public string GirisKimlik { get; set; } = string.Empty;

        [BindProperty]
        public string Sifre { get; set; } = string.Empty;


        public string? GirisHataMesaji { get; set; }

        // Sayfadaki sekme: "giris" ya da "kayit" (Hesap Oluştur)
        public string AktifSekme { get; set; } = "giris";

        // ---- Hesap Oluştur formu ----
        // Öğrenciler hesaplarını kendileri açar; girdikleri bilgiler Ek-16'dan okunanlarla karşılaştırılır (4.3).
        [BindProperty]
        public HesapBilgileri Kayit { get; set; } = new();

        [BindProperty]
        public string? KayitSifre { get; set; }

        [BindProperty]
        public string? KayitSifreTekrar { get; set; }

        public List<string> KayitHatalari { get; set; } = new();
        public string? KayitBasariMesaji { get; set; }

        public IActionResult OnGet()
        {
            string? rol = HttpContext.Session.GetString("KullaniciRolu");
            if (rol == Roller.Admin) return RedirectToPage("/AdminPanel");
            if (rol == Roller.Ogrenci) return RedirectToPage("/OgrenciPanel");

            return Page();
        }

        public async Task<IActionResult> OnPostGirisAsync()
        {
            string kimlik = GirisKimlik?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(kimlik) || string.IsNullOrWhiteSpace(Sifre))
            {
                await LogYazAsync(null, kimlik, false, "Kimlik veya şifre boş");
                GirisHataMesaji = "Kullanıcı bilgisi ve şifre boş bırakılamaz.";
                return Page();
            }

            // Kullanıcı e-posta (öğrenci veya yönetici) ya da öğrenci numarası ile aranır
            string kimlikKucuk = kimlik.ToLower();
            Kullanici? kullanici = await _db.Kullanicilar
                .FirstOrDefaultAsync(k => k.Eposta.ToLower() == kimlikKucuk);

            if (kullanici == null)
            {
                kullanici = await _db.Ogrenciler.FirstOrDefaultAsync(o => o.OgrenciNo == kimlik);
            }

            if (kullanici == null)
            {
                await LogYazAsync(null, kimlik, false, "Kullanıcı bulunamadı");
                GirisHataMesaji = "Kullanıcı adı veya şifre hatalı!";
                return Page();
            }

            // Hesap zaten kilitliyse doğru şifre de olsa giriş yapılmaz
            if (kullanici.KilitliMi)
            {
                await LogYazAsync(kullanici.Id, kimlik, false, "Hesap kilitli");
                GirisHataMesaji = $"Hata: Güvenlik nedeniyle hesap {Kullanici.MaksimumHataliGiris} hatalı deneme sonrası kilitlenmiştir!";
                return Page();
            }

            // GirisYap: şifreyi hash ile doğrular, hatalı denemede sayacı artırır,
            // sınıra ulaşınca hesabı kilitler. Bu değişiklikler aşağıda veritabanına kaydedilir.
            bool basarili = kullanici.GirisYap(Sifre);

            if (!basarili)
            {
                string aciklama = kullanici.KilitliMi
                    ? "Hatalı şifre - hesap kilitlendi"
                    : $"Hatalı şifre ({kullanici.HataliGirisSayisi}/{Kullanici.MaksimumHataliGiris})";

                // Sayaç/kilit güncellemesi ve log kaydı tek SaveChanges ile yazılır
                await LogYazAsync(kullanici.Id, kimlik, false, aciklama);

                GirisHataMesaji = kullanici.KilitliMi
                    ? $"Hesap {Kullanici.MaksimumHataliGiris} hatalı giriş nedeniyle kilitlendi!"
                    : $"Kullanıcı adı veya şifre hatalı! Kalan giriş hakkı: {Kullanici.MaksimumHataliGiris - kullanici.HataliGirisSayisi}";
                return Page();
            }

            // Başarılı giriş: sıfırlanan sayaç ve log kaydı veritabanına yazılır
            await LogYazAsync(kullanici.Id, kimlik, true, "Başarılı giriş");

            HttpContext.Session.SetInt32("KullaniciId", kullanici.Id);

            if (kullanici is Yonetici)
            {
                HttpContext.Session.SetString("KullaniciRolu", Roller.Admin);
                HttpContext.Session.SetString("KullaniciAdi", "Sistem Yöneticisi");
                return RedirectToPage("/AdminPanel");
            }

            var ogrenci = (Ogrenci)kullanici;
            HttpContext.Session.SetString("KullaniciRolu", Roller.Ogrenci);
            HttpContext.Session.SetString("OgrenciNo", ogrenci.OgrenciNo);
            HttpContext.Session.SetString("OgrenciTc", ogrenci.TcKimlikNo);
            HttpContext.Session.SetString("KullaniciAdi", $"{ogrenci.Ad} {ogrenci.Soyad}");
            return RedirectToPage("/OgrenciPanel");
        }

        // Hesap Oluştur: bilgiler Ek-16 kurallarıyla aynı biçim kurallarından geçer, e-posta / öğrenci no / kimlik no
        // başka hesapta olmamalı. Şifre özetlenerek saklanır. Veri setine bakılmaz: veri seti admin karşılaştırması içindir.
        public async Task<IActionResult> OnPostKayitOlAsync()
        {
            AktifSekme = "kayit";
            Kayit.Temizle();

            KayitHatalari = HesapKayitDenetimi.BilgileriDenetle(Kayit);
            KayitHatalari.AddRange(HesapKayitDenetimi.SifreyiDenetle(KayitSifre, KayitSifreTekrar));
            if (KayitHatalari.Count == 0)
                KayitHatalari.AddRange(await HesapKayitDenetimi.TekrarlariDenetleAsync(_db, Kayit));

            if (KayitHatalari.Count > 0)
                return Page();

            var ogrenci = Kayit.YeniOgrenci(Kullanici.ParolayiOzetle(KayitSifre!));
            _db.Ogrenciler.Add(ogrenci);
            await _db.SaveChangesAsync(); // Id log kaydından önce verilir

            await LogYazAsync(ogrenci.Id, ogrenci.OgrenciNo, true, "Hesap oluşturuldu");

            AktifSekme = "giris";
            GirisKimlik = ogrenci.OgrenciNo;
            KayitBasariMesaji = "Hesabınız oluşturuldu. Öğrenci numaranız ya da e-posta adresinizle giriş yapabilirsiniz.";
            Kayit = new HesapBilgileri();
            ModelState.Clear(); // form kutuları gönderilen değerleri değil boş formu göstersin
            return Page();
        }

        // Her giriş denemesini GirisLoglari tablosuna IP adresiyle birlikte yazar.
        // SaveChanges, takip edilen kullanıcıdaki sayaç/kilit değişikliklerini de kaydeder.
        private async Task LogYazAsync(int? kullaniciId, string girilenKimlik, bool basarili, string aciklama)
        {
            _db.GirisLoglari.Add(new GirisLogu
            {
                KullaniciId = kullaniciId,
                GirilenKimlik = girilenKimlik,
                Basarili = basarili,
                IpAdresi = HttpContext.Connection.RemoteIpAddress?.ToString(),
                Aciklama = aciklama,
                Zaman = DateTime.Now
            });
            await _db.SaveChangesAsync();
        }
    }
}
