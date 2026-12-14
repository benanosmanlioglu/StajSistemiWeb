using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StajSistemi.Modeller;
using StajSistemi.Veri;

namespace StajSistemiWeb.Pages
{
    public class VeriSetiYukleModel : YetkiliSayfaModel
    {
        protected override string GerekenRol => Roller.Admin;

        private readonly StajDbContext _db;

        // DbContext, Program.cs'te kaydedildiği için ASP.NET tarafından otomatik verilir
        public VeriSetiYukleModel(StajDbContext db)
        {
            _db = db;
        }

        [BindProperty]
        public IFormFile? CsvDosyasi { get; set; }

        public string? Mesaj { get; set; }
        public bool Basarili { get; set; }
        public int EklenenSayisi { get; set; }
        public int GuncellenenSayisi { get; set; }
        public int AtlananSayisi { get; set; }

        // Atlanan her satırın sebebi (CSV'deki hatalar)
        public List<string> AtlananSatirlar { get; set; } = new();

        // Dosyada olup okunmayan sütunlar (ör. parolaozeti)
        public List<string> YokSayilanSutunlar { get; set; } = new();

        // Veri setindeki kayıtlar ve öğrencilerin kendi açtığı hesap sayısı (sayfada gösterilir)
        public List<VeriSetiKaydi> VeriSeti { get; set; } = new();
        public int HesapSayisi { get; set; }

        private async Task SayilariYukleAsync()
        {
            VeriSeti = await _db.VeriSetiKayitlari.OrderBy(v => v.OgrenciNo).ToListAsync();
            HesapSayisi = await _db.Ogrenciler.CountAsync();
        }

        public async Task<IActionResult> OnGetAsync()
        {
            await SayilariYukleAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (CsvDosyasi == null || CsvDosyasi.Length == 0)
            {
                Mesaj = "Lütfen bir CSV dosyası seçin.";
                await SayilariYukleAsync();
                return Page();
            }

            if (!Path.GetExtension(CsvDosyasi.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
            {
                Mesaj = "Sadece .csv uzantılı dosya yüklenebilir.";
                await SayilariYukleAsync();
                return Page();
            }

            // 1) Yüklenen dosyayı geçici bir dosyaya kaydet
            string geciciYol = Path.GetTempFileName();
            try
            {
                using (var akis = System.IO.File.Create(geciciYol))
                {
                    await CsvDosyasi.CopyToAsync(akis);
                }

                // 2) CSV okuyucu dosyayı veri seti kayıtlarına çevirir; kurallara uymayan
                //    satırları atlayıp sebebini okuyucu.AtlananSatirlar listesine yazar.
                var okuyucu = new OgrenciVeriSetiYoneticisi();
                if (!okuyucu.CsvDosyasindanYukle(geciciYol))
                {
                    Mesaj = "CSV dosyası okunamadı: " + (okuyucu.DosyaHatasi ?? "dosya formatını kontrol edin.");
                    await SayilariYukleAsync();
                    return Page();
                }

                AtlananSatirlar.AddRange(okuyucu.AtlananSatirlar);
                YokSayilanSutunlar = okuyucu.YokSayilanSutunlar;

                // 3) Kayıtlar veri seti tablosuna yazılır: öğrenci no veri setinde varsa kayıt güncellenir,
                //    yoksa eklenir. Veri seti hesap oluşturmaz; öğrenci hesapları bu işlemden etkilenmez.
                var mevcutlar = await _db.VeriSetiKayitlari.ToDictionaryAsync(v => v.OgrenciNo);
                foreach (var kayit in okuyucu.KayitListesi)
                {
                    if (mevcutlar.TryGetValue(kayit.OgrenciNo, out var mevcut))
                    {
                        mevcut.Guncelle(kayit);
                        GuncellenenSayisi++;
                    }
                    else
                    {
                        _db.VeriSetiKayitlari.Add(kayit);
                        mevcutlar[kayit.OgrenciNo] = kayit;
                        EklenenSayisi++;
                    }
                }

                await _db.SaveChangesAsync();

                AtlananSayisi = AtlananSatirlar.Count;
                Basarili = true;
                Mesaj = $"Veri seti: {EklenenSayisi} kayıt eklendi, {GuncellenenSayisi} kayıt güncellendi, {AtlananSayisi} satır atlandı.";
            }
            finally
            {
                if (System.IO.File.Exists(geciciYol)) System.IO.File.Delete(geciciYol);
            }

            await SayilariYukleAsync();
            return Page();
        }
    }
}
