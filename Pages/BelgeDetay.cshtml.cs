using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using StajSistemi.Modeller;
using StajSistemi.Servisler;
using StajSistemi.Veri;

namespace StajSistemiWeb.Pages
{
    // Belgeden okunan bir alan: görünen ad, değer ve okunamadı mı
    public record OkunanAlan(string Ad, string Deger, bool Okunamadi);

    // Admin'in belge detay sayfası: okunan alanlar, kural raporu, "elle kontrol gerekli" alanlar,
    // yüklenen dosya ve elle inceleme (İnceleniyor → Onaylandı → Tamamlandı, ya da not ile Hatalı / Eksik)
    public class BelgeDetayModel : YetkiliSayfaModel
    {
        protected override string GerekenRol => Roller.Admin;

        private static readonly string[] TarayicidaAcilanlar = { ".pdf", ".jpg", ".jpeg", ".png" };

        private readonly StajDbContext _db;
        private readonly BelgeDosyaDeposu _depo;
        private readonly GoogleFormAktarimi _googleForm;

        public BelgeDetayModel(StajDbContext db, BelgeDosyaDeposu depo, GoogleFormAktarimi googleForm)
        {
            _db = db;
            _depo = depo;
            _googleForm = googleForm;
        }

        public Ek16Belgesi Belge { get; set; } = null!;
        public Ogrenci Ogrenci { get; set; } = null!;
        public List<OkunanAlan> Alanlar { get; set; } = new();
        public List<DogrulamaKaydi> KuralRaporu { get; set; } = new();
        public bool DosyaVarMi { get; set; }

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

        // Belgedeki alanlar, Ek16Aktarici'deki anahtar sırasıyla ve aynı görünen adlarla listelenir
        private static List<OkunanAlan> AlanlariHazirla(Ek16Belgesi b)
        {
            static string Tarih(DateTime? t) => t == null || t == default(DateTime) ? "" : t.Value.ToString("dd.MM.yyyy");
            static string EH(bool? d) => d == null ? "" : d.Value ? "E" : "H";
            static string VarYok(bool d) => d ? "Var" : "Yok";
            static string Birlestir(string a, string c) =>
                string.Join(" / ", new[] { a, c }.Where(x => !string.IsNullOrWhiteSpace(x)));

            var degerler = new Dictionary<string, string>
            {
                ["TcKimlikUyruk"] = Birlestir(b.TcKimlikNo, b.Uyruk),
                ["AdSoyad"] = b.AdSoyad,
                ["OncekiStajGunu"] = b.OncekiStajGunu?.ToString() ?? "",
                ["DogumTarihi"] = Tarih(b.DogumTarihi),
                ["OgretimYili"] = b.OgretimYili,
                ["OgrenciNo"] = b.OgrenciNo,
                ["EpostaTelefon"] = Birlestir(b.OgrenciEposta, b.OgrenciTelefonu),
                ["IkametgahAdresi"] = b.OgrenciAdresi,
                ["SaglikYardimStatusu"] = b.SaglikYardimStatusu switch { null => "", 0 => "birden fazla işaretli", var s => s.ToString()! },
                ["FirmaAdi"] = b.FirmaAdi,
                ["YurtdisiStaji"] = EH(b.YurtdisiStajiMi),
                ["HizmetAlani"] = b.FirmaHizmetAlani,
                ["StajBaslamaTarihi"] = Tarih(b.BaslangicTarihi),
                ["FirmaTelefon"] = b.FirmaTelefonu,
                ["StajBitisTarihi"] = Tarih(b.BitisTarihi),
                ["FirmaFaks"] = b.FirmaFaksNo,
                ["StajGunSayisi"] = b.ToplamIsGunu > 0 ? b.ToplamIsGunu.ToString() : "",
                ["FirmaEposta"] = b.FirmaEposta,
                ["HaftaSonuCalisma"] = EH(b.HaftaSonuCalisiliyorMu),
                ["FirmaWeb"] = b.FirmaWebAdresi,
                ["CalisanSayisi"] = b.CalisanSayisi?.ToString() ?? "",
                ["MuhendisSayisi"] = b.IsyerindekiMuhendisSayisi?.ToString() ?? "",
                ["UcretAliyor"] = EH(b.UcretAliyorMu),
                ["FirmaAdres"] = b.FirmaAdresi,
                ["IsverenAdSoyad"] = b.IsverenAdSoyad,
                ["IsverenUnvan"] = b.IsverenUnvani,
                ["IsverenEposta"] = b.IsverenEposta,
                ["IsverenTelefon"] = b.IsverenTelefonu,
                ["KaseImza"] = VarYok(b.KaseVeImzaVarMi),
                ["OgrenciOnayi"] = b.OgrenciOnayVarMi ? "Dolu" : "Boş",
                ["DanismanOnayi"] = b.DanismanOnayVarMi ? "Dolu" : "Boş"
            };

            // OkunamayanAlanlar görünen adları tutar (ör. "Doğum tarihi (okunan "..." beklenen biçimde değil)")
            return degerler
                .Select(d =>
                {
                    string ad = Ek16Aktarici.AlanAdi(d.Key);
                    bool okunamadi = b.OkunamayanAlanlar.Any(o => o == ad || o.StartsWith(ad + " ("));
                    return new OkunanAlan(ad, okunamadi ? "" : d.Value, okunamadi);
                })
                .ToList();
        }
    }
}
