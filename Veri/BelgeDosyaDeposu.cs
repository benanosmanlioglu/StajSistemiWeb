using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace StajSistemi.Veri
{
    // Yüklenen Ek-16 dosyalarını diskte saklar.
    // Klasör wwwroot'un DIŞINDA: dosyalara tarayıcıdan doğrudan adresle ulaşılamaz,
    // sadece yetki kontrolünden geçen admin indirme handler'ı üzerinden açılır.
    public class BelgeDosyaDeposu
    {
        private readonly string _klasor;

        public BelgeDosyaDeposu(IWebHostEnvironment ortam)
        {
            _klasor = Path.Combine(ortam.ContentRootPath, "Yuklemeler");
            Directory.CreateDirectory(_klasor);
        }

        // Dosyayı rastgele (GUID) bir adla kaydeder, kayıtlı adı döner.
        // Öğrencinin verdiği ad kullanılmaz: aynı adlı iki dosya birbirini ezmesin,
        // "../../Program.cs" gibi zararlı adlarla klasör dışına yazılamasın.
        public async Task<string> KaydetAsync(IFormFile dosya, string uzanti)
        {
            string kayitliAd = $"{Guid.NewGuid():N}{uzanti}";
            using (var akis = File.Create(TamYol(kayitliAd)))
            {
                await dosya.CopyToAsync(akis);
            }
            return kayitliAd;
        }

        // GetFileName, adın içindeki klasör kısmını atar; böylece hep bu klasörde kalınır.
        public string TamYol(string kayitliAd) => Path.Combine(_klasor, Path.GetFileName(kayitliAd));

        public bool VarMi(string? kayitliAd) =>
            !string.IsNullOrWhiteSpace(kayitliAd) && File.Exists(TamYol(kayitliAd));

        public void Sil(string? kayitliAd)
        {
            if (VarMi(kayitliAd)) File.Delete(TamYol(kayitliAd!));
        }
    }
}
