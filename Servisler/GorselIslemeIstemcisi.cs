using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace StajSistemi.Servisler
{
    // GorselIslemeApi'nin POST /analiz cevabının web tarafındaki kopyası
    // (iki proje ayrı çalıştığı için ortak kütüphane yerine aynı yapı burada da tanımlıdır)
    public class AnalizSonucu
    {
        public bool BelgeOkunabildi { get; set; }
        public string Kaynak { get; set; } = string.Empty;
        public Dictionary<string, string> OkunanAlanlar { get; set; } = new();
        public List<string> BosAlanlar { get; set; } = new();
        public List<string> IsaretliKutular { get; set; } = new();
        public ImzaKaseDurumu ImzaKase { get; set; } = new();
        public List<string> OkunamayanAlanlar { get; set; } = new();
        public Dictionary<string, string> BicimeUymayanlar { get; set; } = new();
        public Dictionary<string, List<string>> KomsuHucredenAlinanlar { get; set; } = new();
        public List<string> Hatalar { get; set; } = new();
    }

    public class ImzaKaseDurumu
    {
        public bool? KaseImzaVar { get; set; }
        public bool? OgrenciOnayiDolu { get; set; }
        public bool? DanismanOnayiDolu { get; set; }
    }

    // Servis çağrısının sonucu: ya analiz sonucu ya da kullanıcıya gösterilecek hata mesajı
    public class GorselIslemeCevabi
    {
        public AnalizSonucu? Sonuc { get; init; }
        public string? Hata { get; init; }
        public bool BasariliMi => Sonuc != null;
    }

    // Görüntü işleme API'sini HttpClient ile çağıran servis.
    // API kapalıysa veya hata verirse istisna fırlatmaz; anlaşılır bir mesaj döndürür (site çökmez).
    public class GorselIslemeIstemcisi
    {
        private readonly HttpClient _http;
        private readonly ILogger<GorselIslemeIstemcisi> _gunluk;

        private static readonly JsonSerializerOptions JsonAyarlari = new(JsonSerializerDefaults.Web);

        public GorselIslemeIstemcisi(HttpClient http, ILogger<GorselIslemeIstemcisi> gunluk)
        {
            _http = http;
            _gunluk = gunluk;
        }

        public async Task<GorselIslemeCevabi> AnalizEtAsync(Stream dosya, string dosyaAdi, CancellationToken iptal = default)
        {
            try
            {
                using var form = new MultipartFormDataContent();
                var icerik = new StreamContent(dosya);
                icerik.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                form.Add(icerik, "dosya", dosyaAdi);

                using var cevap = await _http.PostAsync("analiz", form, iptal);

                AnalizSonucu? sonuc = null;
                try
                {
                    sonuc = await cevap.Content.ReadFromJsonAsync<AnalizSonucu>(JsonAyarlari, iptal);
                }
                catch (JsonException)
                {
                    // Gövde JSON değilse aşağıda genel hata mesajı verilir
                }

                if (!cevap.IsSuccessStatusCode || sonuc == null)
                {
                    _gunluk.LogWarning("Görüntü işleme servisi HTTP {Kod} döndürdü", (int)cevap.StatusCode);
                    string ayrinti = sonuc?.Hatalar.FirstOrDefault() ?? $"HTTP {(int)cevap.StatusCode}";
                    return new GorselIslemeCevabi { Hata = $"Görüntü işleme servisi belgeyi işleyemedi: {ayrinti}" };
                }

                return new GorselIslemeCevabi { Sonuc = sonuc };
            }
            catch (HttpRequestException ex)
            {
                _gunluk.LogWarning(ex, "Görüntü işleme servisine ulaşılamadı");
                return new GorselIslemeCevabi
                {
                    Hata = "Görüntü işleme servisine ulaşılamadı. Servis şu an kapalı olabilir; lütfen biraz sonra tekrar deneyin. Belgeniz kaydedilmedi."
                };
            }
            catch (TaskCanceledException ex) when (!iptal.IsCancellationRequested)
            {
                _gunluk.LogWarning(ex, "Görüntü işleme servisi zaman aşımına uğradı");
                return new GorselIslemeCevabi
                {
                    Hata = "Görüntü işleme servisi zamanında cevap vermedi. Lütfen biraz sonra tekrar deneyin. Belgeniz kaydedilmedi."
                };
            }
        }
    }
}
