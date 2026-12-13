using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajSistemi.Dogrulama;
using StajSistemi.Dogrulama.Kurallar;
using StajSistemi.Modeller;
using StajSistemi.Servisler;
using StajSistemi.Veri;

namespace StajSistemiWeb.Pages
{
    // Akış: 1) Ek-16 yükle  2) staj tarihleri/günleri (öğrenci seçer)
    //       → görüntü işleme servisi belgeyi okur → doğrulama motoru çalışır
    //       3) doğrulama raporu  4) (Tamamlandı ise) Google Form
    public class OgrenciPanelModel : YetkiliSayfaModel
    {
        protected override string GerekenRol => Roller.Ogrenci;

        private static readonly string[] KabulEdilenUzantilar = { ".doc", ".docx", ".pdf", ".jpeg", ".jpg", ".png" };
        private const long MaksimumDosyaBoyutu = 10 * 1024 * 1024; // 10 MB

        private readonly StajDbContext _db;
        private readonly BelgeDosyaDeposu _depo;
        private readonly GorselIslemeIstemcisi _gorselIslem;
        private readonly TatilTakvimi _tatilTakvimi;
        private readonly GoogleFormAktarimi _googleForm;

        public OgrenciPanelModel(StajDbContext db, BelgeDosyaDeposu depo,
                                 GorselIslemeIstemcisi gorselIslem, TatilTakvimi tatilTakvimi,
                                 GoogleFormAktarimi googleForm)
        {
            _db = db;
            _depo = depo;
            _gorselIslem = gorselIslem;
            _tatilTakvimi = tatilTakvimi;
            _googleForm = googleForm;
        }

        public Ogrenci? AktifOgrenci { get; set; }

        // Öğrencinin veritabanındaki belgesi (henüz yüklemediyse null)
        public Ek16Belgesi? SonBelge { get; set; }

        // Sadece yüklemeden hemen sonra dolu: kural kural ayrıntılı rapor
        public List<KuralSonucu>? DenetimSonuclari { get; set; }

        // Görüntü işleme servisinin belgeyle ilgili notları (ör. tablo yapısı bulunamadı); yalnızca yüklemeden sonra
        public List<string> AnalizNotlari { get; set; } = new();

        public string? BilgiMesaji { get; set; }
        public bool BasariliMi { get; set; }
        public bool GoogleFormHatasi { get; set; }
        public string GoogleFormUyarisi { get; set; } = string.Empty;

        [BindProperty]
        public BelgeFormu Form { get; set; } = new();

        [BindProperty]
        public IFormFile? Ek16Dosyasi { get; set; }

        [BindProperty]
        public string? GoogleFormUrl { get; set; }

        [BindProperty]
        public string? MuhendisBolumu { get; set; }

        // 6.5: Belgede 1-4 mühendis yazıyorsa mühendisin mezun olduğu bölümü soran kutu gösterilir
        public bool MuhendisBolumuSorulsunMu =>
            SonBelge?.IsyerindekiMuhendisSayisi is int sayi
            && sayi >= 1 && sayi < IsverenOnayDogrulayici.BolumSorulacakMuhendisSiniri;

        // Belge yoksa ya da kilitli değilse öğrenci yükleme yapabilir
        public bool YuklemeYapabilirMi => SonBelge == null || SonBelge.OgrenciDuzenleyebilirMi();

        // ---------- Ortak yardımcılar ----------

        // Giriş yapan öğrenciyi ve belgesini veritabanından okur.
        private async Task<bool> VerileriYukleAsync()
        {
            int? kullaniciId = HttpContext.Session.GetInt32("KullaniciId");
            if (kullaniciId == null) return false;

            AktifOgrenci = await _db.Ogrenciler.FirstOrDefaultAsync(o => o.Id == kullaniciId.Value);
            if (AktifOgrenci == null) return false;

            SonBelge = await _db.Ek16Belgeleri
                .Where(b => b.OgrenciId == AktifOgrenci.Id)
                .OrderByDescending(b => b.Id)
                .FirstOrDefaultAsync();

            return true;
        }

        // Session'da kalan öğrenci veritabanında yoksa (ör. veritabanı silindiyse) oturum kapatılır
        private IActionResult OturumuKapat()
        {
            HttpContext.Session.Clear();
            return RedirectToPage("/Index");
        }

        // Panelde yalnızca öğrencinin seçtiği tarih aralığı ve haftalık günler vardır;
        // belgedeki bilgiler artık elle girilmez, görüntü işleme servisi okur.
        private void FormuDoldur()
        {
            Form = SonBelge != null ? BelgeFormu.BelgedenOlustur(SonBelge) : new BelgeFormu();
            MuhendisBolumu = SonBelge?.MuhendisBolumu;
        }

        // ---------- Handler'lar ----------

        public async Task<IActionResult> OnGetAsync()
        {
            if (!await VerileriYukleAsync()) return OturumuKapat();

            FormuDoldur();
            return Page();
        }

        public async Task<IActionResult> OnPostEvrakDogrulaAsync()
        {
            if (!await VerileriYukleAsync()) return OturumuKapat();

            // Tamamlanan belge kilitlidir; formu ekranda kapatmak yetmez, sunucuda da engellenir
            if (!YuklemeYapabilirMi)
            {
                BilgiMesaji = "Belgeniz onaylanıp kilitlendi. Değişiklik için yöneticinin kilidi açması gerekir.";
                FormuDoldur();
                return Page();
            }

            // 1) Dosya kontrolleri (diske yazmadan önce)
            if (Ek16Dosyasi == null || Ek16Dosyasi.Length == 0)
            {
                BilgiMesaji = "Lütfen Ek-16 belgesini seçin.";
                return Page();
            }

            if (Ek16Dosyasi.Length > MaksimumDosyaBoyutu)
            {
                BilgiMesaji = "Dosya boyutu en fazla 10 MB olabilir.";
                return Page();
            }

            string uzanti = Path.GetExtension(Ek16Dosyasi.FileName).ToLowerInvariant();
            if (!KabulEdilenUzantilar.Contains(uzanti))
            {
                BilgiMesaji = "Yalnızca Word (.doc/.docx), PDF, JPEG ve PNG formatları kabul edilir.";
                return Page();
            }

            // 2) Belge görüntü işleme servisine gönderilir. Servis kapalıysa veya hata verirse
            //    site çökmez: mesaj gösterilir, kayıt ve dosya değişmez.
            GorselIslemeCevabi cevap;
            await using (var akis = Ek16Dosyasi.OpenReadStream())
            {
                cevap = await _gorselIslem.AnalizEtAsync(akis, Path.GetFileName(Ek16Dosyasi.FileName), HttpContext.RequestAborted);
            }

            if (!cevap.BasariliMi)
            {
                BilgiMesaji = cevap.Hata;
                return Page();
            }
            var analiz = cevap.Sonuc!;

            // 3) Dosyayı diske kaydet
            string kayitliAd = await _depo.KaydetAsync(Ek16Dosyasi, uzanti);

            // 4) Öğrencinin tek bir belge kaydı vardır: ilk yüklemede oluşur, sonrakilerde güncellenir
            Ek16Belgesi belge;
            if (SonBelge == null)
            {
                belge = new Ek16Belgesi { OgrenciId = AktifOgrenci!.Id };
                _db.Ek16Belgeleri.Add(belge);
            }
            else
            {
                belge = SonBelge;
                _depo.Sil(belge.DosyaYolu); // eski dosya artık gereksiz
            }

            Form.BelgeyeAktar(belge);
            belge.DosyaAdi = Path.GetFileName(Ek16Dosyasi.FileName);
            belge.DosyaYolu = kayitliAd;
            belge.DosyaFormati = uzanti;
            belge.YuklemeTarihi = DateTime.Now;
            belge.GoogleFormSonucunuSifirla();  // yeni belge → Google Form yeniden gönderilir (form adresi kalır)
            belge.MuhendisBolumu = string.Empty; // önceki belgenin mühendis bölümü yeni belgeye taşınmaz
            belge.AdminNotu = string.Empty;      // önceki belgeye yazılan yönetici notu yeni belgeye taşınmaz

            // 5) Servisin okuduğu alanlar belgeye aktarılır, statü "İnceleniyor" olur
            Ek16Aktarici.Aktar(analiz, belge);
            belge.HatalariTemizle(); // HataKayitlari boşalır, Durum = Inceleniyor
            AnalizNotlari = analiz.Hatalar.ToList();

            // Belge hiç okunamadıysa (ör. dönüştürülemeyen .doc) kurallar çalıştırılmaz;
            // dosya reddedilmez, sebebi rapora yazılır.
            if (!analiz.BelgeOkunabildi)
            {
                foreach (var hata in analiz.Hatalar.DefaultIfEmpty("Belge otomatik okunamadı."))
                    belge.HataEkle($"[Belge Okuma] {hata}");

                await _db.SaveChangesAsync();
                await DenetimKayitlariniYazAsync(belge, new List<KuralSonucu>()); // eski belgenin kural raporu silinir
                SonBelge = belge;
                AnalizNotlari.Clear();
                BilgiMesaji = analiz.Hatalar.FirstOrDefault() ?? "Belge otomatik okunamadı.";
                return Page();
            }

            // 6) Doğrulama motoru: başarılıysa belge Tamamlandı + kilitli olur,
            //    değilse HataliVeyaEksik olur ve hatalar belgenin HataKayitlari listesine yazılır
            var motor = new DogrulamaMotoru(_tatilTakvimi);
            var sonuc = motor.BelgeyiDenetle(belge, AktifOgrenci!);

            await _db.SaveChangesAsync();
            await DenetimKayitlariniYazAsync(belge, sonuc.Sonuclar);

            // 7) Belge Tamamlandı olduysa ve form adresi girilmişse Google Form otomatik gönderilir (4.6)
            var formSonucu = await _googleForm.GonderAsync(belge, AktifOgrenci!, HttpContext.RequestAborted);

            SonBelge = belge;
            MuhendisBolumu = belge.MuhendisBolumu;
            DenetimSonuclari = sonuc.Sonuclar;
            BasariliMi = sonuc.GenelBasarili;
            BilgiMesaji = !sonuc.GenelBasarili
                ? "Belgede kural ihlalleri bulundu. Raporu inceleyip düzeltilmiş belgeyi tekrar yükleyin."
                : belge.Durum == BelgeStatusu.Tamamlandi
                    ? "Tüm kontroller başarılı. Belge 'Tamamlandı' statüsüne geçti ve kilitlendi. " + GoogleFormCumlesi(formSonucu)
                    : "Kural ihlali bulunmadı, ancak bazı alanlar belgeden okunamadı ya da OCR okuma hatası olabilir; elle kontrol gerekiyor. Belge 'İnceleniyor' durumunda kaldı; daha net bir tarama yükleyebilirsiniz.";

            return Page();
        }

        // Kural sonuçları admin'in belge detay sayfası için saklanır; belgenin önceki denetim kayıtları silinir.
        // Belge Id'si ilk kayıtta veri tabanınca verildiği için bu metot SaveChanges'ten sonra çağrılır.
        private async Task DenetimKayitlariniYazAsync(Ek16Belgesi belge, List<KuralSonucu> sonuclar)
        {
            _db.DogrulamaKayitlari.RemoveRange(_db.DogrulamaKayitlari.Where(k => k.BelgeId == belge.Id));
            _db.DogrulamaKayitlari.AddRange(sonuclar.Select(s => new DogrulamaKaydi(belge.Id, AktifOgrenci!.OgrenciNo, s)));
            await _db.SaveChangesAsync();
        }

        // 6.5: İş yerinde 5'ten az mühendis varsa öğrenci, mühendisin mezun olduğu bölümü girer.
        // Bu bilgi belgenin onay durumunu değiştirmez (kural yalnızca uyarı verir), sadece kaydedilir.
        public async Task<IActionResult> OnPostMuhendisBolumuAsync()
        {
            if (!await VerileriYukleAsync()) return OturumuKapat();

            // Tamamlanan (kilitli) belgeyi yalnızca admin değiştirebilir
            if (SonBelge != null && !SonBelge.OgrenciDuzenleyebilirMi())
            {
                FormuDoldur();
                BilgiMesaji = "Belgeniz onaylanıp kilitlendi. Değişiklik için yöneticinin kilidi açması gerekir.";
                return Page();
            }

            if (SonBelge == null || !MuhendisBolumuSorulsunMu)
            {
                FormuDoldur();
                BilgiMesaji = "Mühendis bölümü yalnızca belgede 5'ten az mühendis yazıyorsa istenir.";
                return Page();
            }

            if (string.IsNullOrWhiteSpace(MuhendisBolumu))
            {
                FormuDoldur();
                BilgiMesaji = "Lütfen mühendisin mezun olduğu bölümü yazın.";
                return Page();
            }

            SonBelge.MuhendisBolumu = MuhendisBolumu.Trim();
            await _db.SaveChangesAsync();

            FormuDoldur();
            BasariliMi = true;
            BilgiMesaji = "Mühendisin mezun olduğu bölüm kaydedildi.";
            return Page();
        }

        // Form adresi belge Tamamlandı olmadan da girilebilir; belge Tamamlandı olunca form otomatik gönderilir.
        // Belge zaten Tamamlandı ise adres kaydedilir kaydedilmez gönderilir.
        public async Task<IActionResult> OnPostGoogleFormAsync()
        {
            if (!await VerileriYukleAsync()) return OturumuKapat();
            FormuDoldur();

            if (SonBelge == null)
            {
                BilgiMesaji = "Önce Ek-16 belgesini yükleyin.";
                return Page();
            }

            if (SonBelge.GoogleFormDurumu == GoogleFormDurumu.Gonderildi)
            {
                BilgiMesaji = "Bu belge için Google Form zaten gönderildi; adres değiştirilemez.";
                return Page();
            }

            if (!GoogleFormServisi.UrlGecerliMi(GoogleFormUrl, out Uri? adres, out string uyari))
            {
                GoogleFormHatasi = true; // sayfada pop-up açılır
                GoogleFormUyarisi = uyari;
                return Page();
            }

            SonBelge.GoogleFormUrl = adres!.ToString();
            await _db.SaveChangesAsync();

            var formSonucu = await _googleForm.GonderAsync(SonBelge, AktifOgrenci!, HttpContext.RequestAborted);
            BasariliMi = formSonucu?.Basarili ?? true;
            BilgiMesaji = SonBelge.Durum == BelgeStatusu.Tamamlandi
                ? "Google Form adresi kaydedildi. " + GoogleFormCumlesi(formSonucu)
                : "Google Form adresi kaydedildi. Belgeniz 'Tamamlandı' olduğunda bilgileriniz bu forma otomatik gönderilecek.";
            return Page();
        }

        private static string GoogleFormCumlesi(GoogleFormGonderimSonucu? sonuc) => sonuc switch
        {
            null => "Google Form adresini girdiğinizde bilgileriniz forma otomatik gönderilecek.",
            { Basarili: true } => sonuc.Mesaj,
            _ => $"Google Form gönderilemedi: {sonuc.Mesaj} Yönetici formu tekrar gönderebilir."
        };

        public IActionResult OnPostCikis()
        {
            HttpContext.Session.Clear();
            return RedirectToPage("/Index");
        }
    }

    // Öğrencinin panelde seçtiği bilgiler (6.3): staj tarih aralığı ve haftalık çalışma günleri.
    // Sistem iş gününü bunlarla hesaplar, belgedeki tarihler ve gün sayısıyla karşılaştırır.
    // Belgedeki diğer bütün alanları görüntü işleme servisi okur.
    public class BelgeFormu
    {
        public DateTime BaslangicTarihi { get; set; } = new DateTime(2027, 7, 5);
        public DateTime BitisTarihi { get; set; } = new DateTime(2027, 7, 30);

        public List<DayOfWeek> SecilenGunler { get; set; } = new()
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
        };

        public void BelgeyeAktar(Ek16Belgesi belge)
        {
            belge.SecilenBaslangicTarihi = BaslangicTarihi;
            belge.SecilenBitisTarihi = BitisTarihi;
            belge.SecilenHaftalikGunler = SecilenGunler.Distinct().ToList();
        }

        public static BelgeFormu BelgedenOlustur(Ek16Belgesi belge)
        {
            var form = new BelgeFormu { SecilenGunler = belge.SecilenHaftalikGunler.ToList() };
            if (belge.SecilenBaslangicTarihi != default) form.BaslangicTarihi = belge.SecilenBaslangicTarihi;
            if (belge.SecilenBitisTarihi != default) form.BitisTarihi = belge.SecilenBitisTarihi;
            return form;
        }
    }
}
