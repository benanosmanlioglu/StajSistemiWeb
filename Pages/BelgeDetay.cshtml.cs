using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using StajSistemi.Dogrulama;
using StajSistemi.Modeller;
using StajSistemi.Servisler;
using StajSistemi.Veri;

namespace StajSistemiWeb.Pages
{
    // Belgeden okunan bir alan: anahtar, görünen ad, değer ve okunamadı mı
    public record OkunanAlan(string Anahtar, string Ad, string Deger, bool Okunamadi);

    // Admin'in belge detay sayfası: okunan alanlar, kural raporu, "elle kontrol gerekli" alanlar,
    // yüklenen dosya ve elle inceleme (İnceleniyor → Onaylandı → Tamamlandı, ya da not ile Hatalı / Eksik).
    // Ayrıca belgeden okunanların veri setiyle karşılaştırması ve admin'in alan düzeltmesi (Tamamlandı belgede de).
    public class BelgeDetayModel : YetkiliSayfaModel
    {
        protected override string GerekenRol => Roller.Admin;

        private static readonly string[] TarayicidaAcilanlar = { ".pdf", ".jpg", ".jpeg", ".png" };

        private readonly StajDbContext _db;
        private readonly BelgeDosyaDeposu _depo;
        private readonly GoogleFormAktarimi _googleForm;
        private readonly TatilTakvimi _tatilTakvimi;

        public BelgeDetayModel(StajDbContext db, BelgeDosyaDeposu depo, GoogleFormAktarimi googleForm, TatilTakvimi tatilTakvimi)
        {
            _db = db;
            _depo = depo;
            _googleForm = googleForm;
            _tatilTakvimi = tatilTakvimi;
        }

        public Ek16Belgesi Belge { get; set; } = null!;
        public Ogrenci Ogrenci { get; set; } = null!;
        public List<OkunanAlan> Alanlar { get; set; } = new();
        public List<DogrulamaKaydi> KuralRaporu { get; set; } = new();
        public bool DosyaVarMi { get; set; }

        // Belgeden okunanların admin'in yüklediği veri setindeki kayıtla karşılaştırması
        public VeriSetiKarsilastirmasi VeriSeti { get; set; } = new();

        // Alan düzeltme formu: anahtar → yeni değer
        [BindProperty]
        public Dictionary<string, string?> Duzeltme { get; set; } = new();

        public List<string> DuzeltmeHatalari { get; set; } = new();

        // PDF ve görüntüler sayfada gösterilir; Word dosyası yalnızca indirilebilir
        public bool TarayicidaAcilirMi => TarayicidaAcilanlar.Contains(Belge.DosyaFormati.ToLowerInvariant());
        // Gönderim başarısız olduysa (internet yok, form kapalı) admin tekrar gönderebilir; başarılı gönderim tekrarlanmaz
        public bool TekrarGonderilebilirMi => Belge.GoogleFormGonderilebilirMi;

        public bool GorselMi => Belge.DosyaFormati.ToLowerInvariant() is ".jpg" or ".jpeg" or ".png";

        [BindProperty]
        public string? Not { get; set; }

        public string? BilgiMesaji { get; set; }
        public bool HataMi { get; set; }

        private async Task<bool> YukleAsync(int id)
        {
            var belge = await _db.Ek16Belgeleri.FindAsync(id);
            if (belge == null) return false;
            var ogrenci = await _db.Ogrenciler.FindAsync(belge.OgrenciId);
            if (ogrenci == null) return false;

            Belge = belge;
            Ogrenci = ogrenci;
            DosyaVarMi = _depo.VarMi(belge.DosyaYolu);
            KuralRaporu = await _db.DogrulamaKayitlari.Where(k => k.BelgeId == id).OrderBy(k => k.Id).ToListAsync();
            Alanlar = AlanlariHazirla(belge);
            VeriSeti = VeriSetiKarsilastirici.Karsilastir(belge, ogrenci, await _db.VeriSetiKayitlari.ToListAsync());
            return true;
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            if (!await YukleAsync(id)) return NotFound();
            return Page();
        }

        // Yüklenen dosya: indir=false ise tarayıcıda açılır (PDF/görüntü), true ise indirilir.
        // Dosyalar wwwroot dışında olduğu için tek yol bu handler, o da sadece admin'e açık.
        public async Task<IActionResult> OnGetDosyaAsync(int id, bool indir = false)
        {
            var belge = await _db.Ek16Belgeleri.FindAsync(id);
            if (belge == null || !_depo.VarMi(belge.DosyaYolu)) return NotFound();

            if (!new FileExtensionContentTypeProvider().TryGetContentType(belge.DosyaAdi, out string? turu))
                turu = "application/octet-stream";

            string yol = _depo.TamYol(belge.DosyaYolu);
            return indir ? PhysicalFile(yol, turu, belge.DosyaAdi) : PhysicalFile(yol, turu);
        }

        public Task<IActionResult> OnPostOnaylaAsync(int id) =>
            IslemYapAsync(id, b => b.AdminOnayla(), "Belge elle incelendi ve 'Onaylandı' yapıldı.",
                          "Yalnızca 'İnceleniyor' durumundaki belge onaylanabilir.");

        // Tamamlanan belgenin Google Form'u (öğrenci adres girdiyse) otomatik gönderilir
        public async Task<IActionResult> OnPostTamamlaAsync(int id)
        {
            var sonuc = await IslemYapAsync(id, b => b.AdminTamamla(), "Belge 'Tamamlandı' yapıldı ve kilitlendi. Ek-17 listesine eklenebilir.",
                                            "Yalnızca 'Onaylandı' durumundaki belge tamamlanabilir.");
            if (!HataMi && Belge != null)
            {
                var form = await _googleForm.GonderAsync(Belge, Ogrenci, HttpContext.RequestAborted);
                if (form != null)
                {
                    BilgiMesaji += form.Basarili ? $" Google Form gönderildi: {form.Mesaj}" : $" Google Form gönderilemedi: {form.Mesaj}";
                    HataMi = !form.Basarili;
                }
            }
            return sonuc;
        }

        public async Task<IActionResult> OnPostGoogleFormGonderAsync(int id)
        {
            if (!await YukleAsync(id)) return NotFound();

            if (!Belge.GoogleFormGonderilebilirMi)
            {
                BilgiMesaji = Belge.GoogleFormDurumu == GoogleFormDurumu.Gonderildi
                    ? "Bu belge için Google Form zaten gönderildi; aynı belge ikinci kez gönderilmez."
                    : "Google Form yalnızca 'Tamamlandı' durumundaki ve form adresi girilmiş belge için gönderilebilir.";
                HataMi = true;
                return Page();
            }

            var form = await _googleForm.GonderAsync(Belge, Ogrenci, HttpContext.RequestAborted);
            if (form == null)
            {
                BilgiMesaji = "Bu belge için başka bir gönderim sürüyor; birazdan sayfayı yenileyin.";
                HataMi = true;
            }
            else
            {
                BilgiMesaji = form.Basarili ? $"Google Form gönderildi: {form.Mesaj}" : $"Google Form gönderilemedi: {form.Mesaj}";
                HataMi = !form.Basarili;
            }
            return Page();
        }

        public Task<IActionResult> OnPostHataliAsync(int id) =>
            IslemYapAsync(id, b => b.AdminHataliIsaretle(Not ?? string.Empty), "Belge not ile 'Hatalı / Eksik' yapıldı; öğrenci notu panelinde görür.",
                          string.IsNullOrWhiteSpace(Not)
                              ? "Hatalı / Eksik yapmak için öğrenciye gösterilecek bir not yazın."
                              : "Yalnızca 'İnceleniyor' ya da 'Onaylandı' durumundaki belge Hatalı / Eksik yapılabilir.");

        // Tamamlanmış belgenin kilidini açar → "İnceleniyor" olur, öğrenci yeniden yükleyebilir
        public Task<IActionResult> OnPostKilidiAcAsync(int id) =>
            IslemYapAsync(id, b => { b.AdminGuncellemeIzniVer(); return true; },
                          "Belge kilidi açıldı; belge 'İnceleniyor' oldu, öğrenci yeniden yükleme yapabilir.", "");

        public async Task<IActionResult> OnPostSilAsync(int id)
        {
            var belge = await _db.Ek16Belgeleri.FindAsync(id);
            if (belge == null) return NotFound();

            await AdminPanelModel.BelgeyiSilAsync(_db, _depo, belge);
            return RedirectToPage("/AdminPanel");
        }

        private async Task<IActionResult> IslemYapAsync(int id, Func<Ek16Belgesi, bool> islem, string basariMesaji, string hataMesaji)
        {
            if (!await YukleAsync(id)) return NotFound();

            if (islem(Belge))
            {
                await _db.SaveChangesAsync();
                BilgiMesaji = basariMesaji;
                Not = null;
            }
            else
            {
                BilgiMesaji = hataMesaji;
                HataMi = true;
            }
            return Page();
        }

        // Admin belgedeki alanları düzeltir (her durumda, Tamamlandı belgede de). Değişen her alan belgenin
        // düzeltme listesine yazılır (öğrenci de görür), "okunamadı" listesinden çıkar ve kurallar yeniden çalışır.
        // Tamamlandı belge Tamamlandı ve kilitli kalır; yeni raporda hata çıkarsa admin uyarılır, gerekirse kilidi açar.
        // Diğer durumlarda statü kuralların sonucuna göre değişir; belge böylece Tamamlandı olursa Google Form gönderilir.
        public async Task<IActionResult> OnPostDuzeltAsync(int id)
        {
            if (!await YukleAsync(id)) return NotFound();

            var degisiklikler = new List<string>();
            var duzeltilenler = new List<string>();
            foreach (var anahtar in Ek16Aktarici.DuzeltilebilirAlanlar)
            {
                if (!Duzeltme.TryGetValue(anahtar, out string? yeni)) continue;
                yeni = yeni?.Trim() ?? string.Empty;

                bool okunamadi = Ek16Aktarici.OkunamadiMi(Belge, anahtar);
                string eski = okunamadi ? string.Empty : Ek16Aktarici.AlanDegeri(Belge, anahtar);
                if (yeni == eski) continue;
                if (yeni.Length == 0 && okunamadi) continue; // okunamayan alana değer yazılmadı

                if (!Ek16Aktarici.AlanaYaz(Belge, anahtar, yeni, out string hata))
                {
                    DuzeltmeHatalari.Add(hata);
                    continue;
                }

                string ad = Ek16Aktarici.AlanAdi(anahtar);
                degisiklikler.Add($"{DateTime.Now:dd.MM.yyyy HH:mm} · {ad}: \"{(okunamadi ? "okunamadı" : eski)}\" → \"{Ek16Aktarici.AlanDegeri(Belge, anahtar)}\"");
                duzeltilenler.Add(ad);
                Belge.OkunamayanAlanlar.RemoveAll(o => o == ad || o.StartsWith(ad + " (", StringComparison.Ordinal));
                if (yeni.Length > 0) Belge.BosAlanlar.Remove(ad);
            }

            if (DuzeltmeHatalari.Count > 0)
            {
                // Hiçbir değişiklik kaydedilmez; takip edilen belge veri tabanından yeniden okunur
                await _db.Entry(Belge).ReloadAsync();
                Alanlar = AlanlariHazirla(Belge);
                BilgiMesaji = "Düzeltme kaydedilmedi; hatalı değerleri düzeltin.";
                HataMi = true;
                return Page();
            }

            if (degisiklikler.Count == 0)
            {
                BilgiMesaji = "Değişen alan yok.";
                return Page();
            }

            Belge.AdminDuzeltmeleri.AddRange(degisiklikler);

            // Kurallar düzeltilmiş değerlerle yeniden çalışır
            bool tamamlandiydi = Belge.Durum == BelgeStatusu.Tamamlandi;
            Ek16Aktarici.OkunamayanAnahtarlariGeriKur(Belge);
            var sonuc = new DogrulamaMotoru(_tatilTakvimi).BelgeyiDenetle(Belge, Ogrenci);
            if (tamamlandiydi)
            {
                Belge.Durum = BelgeStatusu.Tamamlandi;
                Belge.KilitliMi = true;
            }

            await _db.SaveChangesAsync();
            await OgrenciPanelModel.DenetimKayitlariniYazAsync(_db, Belge, Ogrenci.OgrenciNo, sonuc.Sonuclar);

            ModelState.Clear();
            await YukleAsync(id);
            BilgiMesaji = $"{duzeltilenler.Count} alan düzeltildi ({string.Join(", ", duzeltilenler)}); kurallar yeniden çalıştırıldı. ";
            if (tamamlandiydi)
            {
                BilgiMesaji += sonuc.GenelBasarili
                    ? "Belge 'Tamamlandı' ve kilitli kaldı."
                    : "Uyarı: düzeltilmiş alanlarla kural ihlali var (kural raporuna bakın). Belge 'Tamamlandı' ve kilitli kaldı; gerekirse kilidi açın.";
                HataMi = !sonuc.GenelBasarili;
            }
            else
            {
                BilgiMesaji += $"Belgenin yeni durumu: {Belge.Durum.Metin()}.";
                if (Belge.Durum == BelgeStatusu.Tamamlandi)
                {
                    var form = await _googleForm.GonderAsync(Belge, Ogrenci, HttpContext.RequestAborted);
                    if (form != null)
                        BilgiMesaji += form.Basarili ? $" Google Form gönderildi: {form.Mesaj}" : $" Google Form gönderilemedi: {form.Mesaj}";
                }
            }
            return Page();
        }

        // Belgedeki alanlar, Ek16Aktarici'deki anahtar sırasıyla ve aynı görünen adlarla listelenir
        private static List<OkunanAlan> AlanlariHazirla(Ek16Belgesi b) =>
            Ek16Aktarici.DuzeltilebilirAlanlar
                .Select(anahtar =>
                {
                    bool okunamadi = Ek16Aktarici.OkunamadiMi(b, anahtar);
                    return new OkunanAlan(anahtar, Ek16Aktarici.AlanAdi(anahtar), okunamadi ? "" : Ek16Aktarici.AlanDegeri(b, anahtar), okunamadi);
                })
                .ToList();
    }
}
