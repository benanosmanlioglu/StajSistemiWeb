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
        public int AtlananSayisi { get; set; }

        // Atlanan her satırın sebebi (CSV'deki hatalar + veritabanında zaten olanlar)
        public List<string> AtlananSatirlar { get; set; } = new();

        // Veritabanında kayıtlı öğrenci sayısı (sayfada gösterilir)
        public int KayitliOgrenciSayisi { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            KayitliOgrenciSayisi = await _db.Ogrenciler.CountAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (CsvDosyasi == null || CsvDosyasi.Length == 0)
            {
                Mesaj = "Lütfen bir CSV dosyası seçin.";
                KayitliOgrenciSayisi = await _db.Ogrenciler.CountAsync();
                return Page();
            }

            if (!Path.GetExtension(CsvDosyasi.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
            {
                Mesaj = "Sadece .csv uzantılı dosya yüklenebilir.";
                KayitliOgrenciSayisi = await _db.Ogrenciler.CountAsync();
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

                // 2) CSV okuyucu dosyayı Ogrenci nesnelerine çevirir; kurallara uymayan
                //    satırları atlayıp sebebini okuyucu.AtlananSatirlar listesine yazar.
                var okuyucu = new OgrenciVeriSetiYoneticisi();
                if (!okuyucu.CsvDosyasindanYukle(geciciYol))
                {
                    Mesaj = "CSV dosyası okunamadı: " + (okuyucu.DosyaHatasi ?? "dosya formatını kontrol edin.");
                    KayitliOgrenciSayisi = await _db.Ogrenciler.CountAsync();
                    return Page();
                }

                AtlananSatirlar.AddRange(okuyucu.AtlananSatirlar);

                // 3) Kayıtları veritabanına yaz. Id'yi veritabanı verdiği için sadece e-posta ve
                //    öğrenci no'ya bakılır; zaten kayıtlıysa tekrar eklenmez.
                foreach (var ogrenci in okuyucu.OgrenciListesi)
                {
                    string epostaKucuk = ogrenci.Eposta.ToLower();
                    bool zatenVar = await _db.Kullanicilar.AnyAsync(k => k.Eposta.ToLower() == epostaKucuk)
                                 || await _db.Ogrenciler.AnyAsync(o => o.OgrenciNo == ogrenci.OgrenciNo);

                    if (zatenVar)
                    {
                        AtlananSatirlar.Add($"Öğrenci no {ogrenci.OgrenciNo}: e-posta veya öğrenci no veritabanında zaten kayıtlı");
                        continue;
                    }

                    _db.Ogrenciler.Add(ogrenci);
                    EklenenSayisi++;
                }

                await _db.SaveChangesAsync();

                AtlananSayisi = AtlananSatirlar.Count;
                Basarili = true;
                Mesaj = $"{EklenenSayisi} öğrenci veritabanına eklendi, {AtlananSayisi} satır atlandı.";
            }
            finally
            {
                if (System.IO.File.Exists(geciciYol)) System.IO.File.Delete(geciciYol);
            }

            KayitliOgrenciSayisi = await _db.Ogrenciler.CountAsync();
            return Page();
        }
    }
}
