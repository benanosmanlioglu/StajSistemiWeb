using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajSistemi.Modeller;
using StajSistemi.Servisler;
using StajSistemi.Veri;

namespace StajSistemiWeb.Pages
{
    // Tablodaki bir satır: belge + sahibi olan öğrenci + belgenin veri setiyle karşılaştırması
    public record BasvuruSatiri(Ek16Belgesi Belge, Ogrenci Ogrenci, VeriSetiKarsilastirmasi? VeriSeti = null);

    // Admin paneli sekmeleri (?sekme=...):
    //  basvurular  : bütün başvurular, statü / öğrenci no-ad / yükleme tarihine göre filtre
    //  tamamlandi  : Tamamlandı belgeler; seçilenlerden Ek-17 listesi (.xlsx) üretilir
    //  hesaplar    : hatalı girişlerle kilitlenen öğrenci hesapları
    //  rapor       : statü dağılımı ve en sık hatalar
    // Belgenin ayrıntısı, elle inceleme ve onay adımları BelgeDetay sayfasındadır.
    public class AdminPanelModel : YetkiliSayfaModel
    {
        protected override string GerekenRol => Roller.Admin;

        public static readonly string[] Sekmeler = { "basvurular", "tamamlandi", "hesaplar", "rapor" };

        private static readonly CompareInfo TurkceKarsilastirma = new CultureInfo("tr-TR").CompareInfo;

        private readonly StajDbContext _db;
        private readonly BelgeDosyaDeposu _depo;
        private readonly Ek17Uretici _ek17Uretici;

        public AdminPanelModel(StajDbContext db, BelgeDosyaDeposu depo, Ek17Uretici ek17Uretici)
        {
            _db = db;
            _depo = depo;
            _ek17Uretici = ek17Uretici;
        }

        [BindProperty(SupportsGet = true)]
        public string Sekme { get; set; } = "basvurular";

        // ---- Başvuru filtreleri (GET) ----
        [BindProperty(SupportsGet = true)]
        public BelgeStatusu? Statu { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Arama { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? BaslangicTarihi { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? BitisTarihi { get; set; }

        // Veri seti karşılaştırmasına göre filtre: "uyusuyor", "fark", "bulunamadi"
        [BindProperty(SupportsGet = true)]
        public string? VeriSetiDurumu { get; set; }

        // ---- Ek-17 formu (POST) ----
        [BindProperty]
        public List<int> SeciliBelgeler { get; set; } = new();

        [BindProperty]
        public bool HepsiSecili { get; set; }

        [BindProperty]
        public string? Donem { get; set; }

        [BindProperty]
        public string? DuzenleyenAdSoyad { get; set; }

        [BindProperty]
        public string? DuzenleyenTelefon { get; set; }

        public List<BasvuruSatiri> Basvurular { get; set; } = new();
        public List<BasvuruSatiri> Tamamlananlar { get; set; } = new();
        public List<Ogrenci> KilitliHesaplar { get; set; } = new();
        public int ToplamOgrenci { get; set; }
        public int BelgesizOgrenci { get; set; }
        public int VeriSetiKayitSayisi { get; set; }

        // Rapor sekmesi
        public List<StatuSayisi> StatuDagilimi { get; set; } = new();
        public List<HataSayisi> EnSikHatalar { get; set; } = new();
        public double BasariOrani { get; set; }
        public int ToplamBelge { get; set; }

        public string? BilgiMesaji { get; set; }
        public bool HataMi { get; set; }

        // ---------- Veri yükleme ----------

        private async Task VerileriYukleAsync()
        {
            if (!Sekmeler.Contains(Sekme)) Sekme = "basvurular";

            var ogrenciler = await _db.Ogrenciler.ToDictionaryAsync(o => o.Id);
            var belgeler = await _db.Ek16Belgeleri.OrderByDescending(b => b.YuklemeTarihi).ToListAsync();
            var veriSeti = await _db.VeriSetiKayitlari.ToListAsync();
            ToplamOgrenci = ogrenciler.Count;
            BelgesizOgrenci = ogrenciler.Keys.Count(id => belgeler.All(b => b.OgrenciId != id));
            VeriSetiKayitSayisi = veriSeti.Count;

            // Her belge, öğrenci no / kimlik no ile eşleşen veri seti kaydıyla karşılaştırılır (durumu değiştirmez)
            var satirlar = belgeler
                .Where(b => ogrenciler.ContainsKey(b.OgrenciId))
                .Select(b => new BasvuruSatiri(b, ogrenciler[b.OgrenciId],
                                               VeriSetiKarsilastirici.Karsilastir(b, ogrenciler[b.OgrenciId], veriSeti)))
                .ToList();

            Basvurular = Filtrele(satirlar).ToList();
            Tamamlananlar = satirlar
                .Where(s => s.Belge.Durum == BelgeStatusu.Tamamlandi)
                .OrderBy(s => s.Ogrenci.OgrenciNo)
                .ToList();
            KilitliHesaplar = ogrenciler.Values.Where(o => o.KilitliMi).OrderBy(o => o.OgrenciNo).ToList();

            var rapor = new StajRaporYoneticisi();
            ToplamBelge = belgeler.Count;
            StatuDagilimi = rapor.StatuDagilimi(belgeler);
            EnSikHatalar = rapor.EnSikHatalar(belgeler);
            BasariOrani = rapor.BasariOrani(belgeler);
        }

        private IEnumerable<BasvuruSatiri> Filtrele(IEnumerable<BasvuruSatiri> satirlar)
        {
            if (Statu != null)
                satirlar = satirlar.Where(s => s.Belge.Durum == Statu);

            if (!string.IsNullOrWhiteSpace(Arama))
            {
                // Öğrenci numarası ya da ad/soyad (Türkçe büyük-küçük harf farkı gözetilmez)
                string aranan = Arama.Trim();
                satirlar = satirlar.Where(s =>
                    s.Ogrenci.OgrenciNo.Contains(aranan, StringComparison.Ordinal)
                    || TurkceKarsilastirma.IndexOf($"{s.Ogrenci.Ad} {s.Ogrenci.Soyad}", aranan, CompareOptions.IgnoreCase) >= 0);
            }

            if (!string.IsNullOrWhiteSpace(VeriSetiDurumu))
                satirlar = satirlar.Where(s => s.VeriSeti?.FiltreDegeri == VeriSetiDurumu);

            // Yükleme tarihine göre (bitiş günü dahil)
            if (BaslangicTarihi != null)
                satirlar = satirlar.Where(s => s.Belge.YuklemeTarihi >= BaslangicTarihi.Value.Date);
            if (BitisTarihi != null)
                satirlar = satirlar.Where(s => s.Belge.YuklemeTarihi < BitisTarihi.Value.Date.AddDays(1));

            return satirlar;
        }

        // ---------- Handler'lar ----------

        public async Task<IActionResult> OnGetAsync()
        {
            await VerileriYukleAsync();
            return Page();
        }

        // Seçilen (ya da bütün) Tamamlandı belgelerden resmi Ek-17 listesi üretilir ve indirilir
        public async Task<IActionResult> OnPostEk17Async()
        {
            Sekme = "tamamlandi";

            string? hata = null;
            if (!Ek17Uretici.DonemGecerliMi(Donem))
                hata = "Dönemi \"2026-2027\" biçiminde girin (ardışık iki yıl).";
            else if (string.IsNullOrWhiteSpace(DuzenleyenAdSoyad))
                hata = "Düzenleyenin adı soyadı boş bırakılamaz.";

            var sorgu = _db.Ek16Belgeleri.Where(b => b.Durum == BelgeStatusu.Tamamlandi);
            if (!HepsiSecili) sorgu = sorgu.Where(b => SeciliBelgeler.Contains(b.Id));
            var belgeler = await sorgu.ToListAsync();

            // Listeye yalnızca Tamamlandı belgeler girer: seçilenlerden biri Tamamlandı değilse
            // (ör. bu arada kilidi açıldıysa) liste hiç üretilmez
            if (hata == null && !HepsiSecili && SeciliBelgeler.Count > 0 && belgeler.Count != SeciliBelgeler.Distinct().Count())
                hata = "Seçilen belgelerden bazıları 'Tamamlandı' değil; Ek-17 listesine yalnızca Tamamlandı belgeler girebilir.";
            else if (hata == null && belgeler.Count == 0)
                hata = "Listeye eklenecek öğrenci seçin.";

            if (hata != null)
            {
                await VerileriYukleAsync();
                BilgiMesaji = hata;
                HataMi = true;
                return Page();
            }

            var ogrenciIdleri = belgeler.Select(b => b.OgrenciId).ToList();
            var ogrenciler = await _db.Ogrenciler.Where(o => ogrenciIdleri.Contains(o.Id)).ToDictionaryAsync(o => o.Id);
            var satirlar = belgeler.Select(b => new Ek17Satiri(b, ogrenciler[b.OgrenciId])).ToList();

            byte[] dosya = _ek17Uretici.ListeUret(satirlar, Donem!, DuzenleyenAdSoyad!, DuzenleyenTelefon ?? string.Empty, DateTime.Today);
            return File(dosya, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"Ek17_{Donem!.Trim()}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
        }

        // Tamamlanmış (kilitli) belgenin kilidini açar → belge "İnceleniyor" olur, öğrenci tekrar yükleyebilir
        public async Task<IActionResult> OnPostBelgeKilidiniAcAsync(int belgeId)
        {
            var belge = await _db.Ek16Belgeleri.FindAsync(belgeId);
            if (belge == null) return NotFound();

            belge.AdminGuncellemeIzniVer();
            await _db.SaveChangesAsync();

            await VerileriYukleAsync();
            BilgiMesaji = $"{OgrenciAdi(belge.OgrenciId)} isimli öğrencinin belge kilidi açıldı, öğrenci yeniden yükleme yapabilir.";
            return Page();
        }

        // Belge kaydını, kural raporunu ve diskteki dosyasını siler
        public async Task<IActionResult> OnPostBelgeSilAsync(int belgeId)
        {
            var belge = await _db.Ek16Belgeleri.FindAsync(belgeId);
            if (belge == null) return NotFound();

            await BelgeyiSilAsync(_db, _depo, belge);

            await VerileriYukleAsync();
            BilgiMesaji = $"{OgrenciAdi(belge.OgrenciId)} isimli öğrencinin Ek-16 belgesi silindi.";
            return Page();
        }

        // Hatalı girişlerle kilitlenen öğrenci hesabını açar (deneme sayacı sıfırlanır)
        public async Task<IActionResult> OnPostHesapKilidiniAcAsync(int ogrenciId)
        {
            var ogrenci = await _db.Ogrenciler.FindAsync(ogrenciId);
            if (ogrenci == null) return NotFound();

            ogrenci.HesapKilidiniAc();
            await _db.SaveChangesAsync();

            Sekme = "hesaplar";
            await VerileriYukleAsync();
            BilgiMesaji = $"{ogrenci.Ad} {ogrenci.Soyad} ({ogrenci.OgrenciNo}) isimli öğrencinin hesap kilidi açıldı.";
            return Page();
        }

        public IActionResult OnPostCikis()
        {
            HttpContext.Session.Clear();
            return RedirectToPage("/Index");
        }

        // Admin paneli ve belge detay sayfası aynı silme işlemini kullanır
        public static async Task BelgeyiSilAsync(StajDbContext db, BelgeDosyaDeposu depo, Ek16Belgesi belge)
        {
            depo.Sil(belge.DosyaYolu);
            db.DogrulamaKayitlari.RemoveRange(db.DogrulamaKayitlari.Where(k => k.BelgeId == belge.Id));
            db.Ek16Belgeleri.Remove(belge);
            await db.SaveChangesAsync();
        }

        private string OgrenciAdi(int ogrenciId)
        {
            var o = Basvurular.Concat(Tamamlananlar).FirstOrDefault(s => s.Ogrenci.Id == ogrenciId)?.Ogrenci
                    ?? _db.Ogrenciler.Local.FirstOrDefault(x => x.Id == ogrenciId);
            return o != null ? $"{o.Ad} {o.Soyad}" : $"#{ogrenciId}";
        }
    }
}
