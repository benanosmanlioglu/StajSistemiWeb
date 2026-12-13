using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using GorselIslemeApi.Goruntu;
using OpenCvSharp;

namespace GorselIslemeApi.Servisler
{
    public class OcrAyarlari
    {
        public string Adres { get; set; } = "https://api.ocr.space/parse/image";

        // OCR.space motoru (3: en iyi doğruluk). Yedek motor kullanılmaz.
        public int Motor { get; set; } = 3;
        public string Dil { get; set; } = "auto";

        // Tek bir OCR isteği için en fazla bekleme süresi
        public int ZamanAsimiSaniye { get; set; } = 20;

        // Ücretsiz plan dosya sınırı 1 MB
        public int MaksimumBayt { get; set; } = 1_000_000;

        // Aynı görüntü için kota harcanmasın diye cevaplar diske yazılır. Boşsa geçici klasör kullanılır.
        public string OnbellekKlasoru { get; set; } = string.Empty;

        // user-secrets'tan gelir: dotnet user-secrets set "OcrSpace:ApiKey" "..."
        public string? ApiKey { get; set; }
    }

    public class OcrHatasi : Exception
    {
        // true: servis cevap vermedi / HTTP hatası (servis kaynaklı). false: anahtar yok vb.
        public bool ServisKaynakli { get; }

        public OcrHatasi(string mesaj, bool servisKaynakli = false) : base(mesaj)
        {
            ServisKaynakli = servisKaynakli;
        }
    }

    // Bir OCR isteğinin sonucu: düz metin ve (istenirse) kelime kutuları.
    // Kutular gönderilen görüntünün koordinatındadır (küçültme varsa geri çevrilmiş).
    public class OcrSonucu
    {
        public string Metin { get; set; } = string.Empty;
        public List<SayfaKelimesi> Kelimeler { get; set; } = new();
        public int Motor { get; set; }
        public bool OnbellektenMi { get; set; }
    }

    // OCR.space API'si
    public class OcrSpaceIstemcisi
    {
        private readonly HttpClient _http;
        private readonly OcrAyarlari _ayarlar;

        public OcrSpaceIstemcisi(HttpClient http, Microsoft.Extensions.Options.IOptions<OcrAyarlari> ayarlar)
        {
            _http = http;
            _ayarlar = ayarlar.Value;
        }

        public OcrAyarlari Ayarlar => _ayarlar;

        // Görüntüyü ayarlardaki motorla (varsayılan 3) okur. Yedek motor yoktur:
        // servis hatası, zaman aşımı ya da işleme hatasında OcrHatasi fırlatılır.
        public async Task<OcrSonucu> OkuAsync(Mat gri, bool kelimeKutulari, CancellationToken iptal)
        {
            if (string.IsNullOrWhiteSpace(_ayarlar.ApiKey))
                throw new OcrHatasi("OCR anahtarı tanımlı değil (OcrSpace:ApiKey, user-secrets).");

            // 1 MB sınırı: önce JPEG kalitesi düşürülür, yetmezse görüntü küçültülür
            byte[] veri = Sikistir(gri, _ayarlar.MaksimumBayt, out double kucultmeOrani);
            return await MotorlaOkuAsync(veri, _ayarlar.Motor, kelimeKutulari, kucultmeOrani, iptal);
        }

        private async Task<OcrSonucu> MotorlaOkuAsync(byte[] veri, int motor, bool kelimeKutulari, double kucultmeOrani,
                                                      CancellationToken iptal)
        {
            string anahtar = OnbellekAnahtari(veri, motor, kelimeKutulari);
            string? govde = OnbellektenOku(anahtar);
            bool onbellekten = govde != null;

            if (govde == null)
            {
                govde = await IstekGonderAsync(veri, motor, kelimeKutulari, iptal);
                // Hatalı cevaplar önbelleğe yazılmaz; CevabiCoz hata fırlatırsa dosya oluşmaz
                var deneme = CevabiCoz(govde, kucultmeOrani);
                OnbellegeYaz(anahtar, govde);
                deneme.Motor = motor;
                return deneme;
            }

            var sonuc = CevabiCoz(govde, kucultmeOrani);
            sonuc.Motor = motor;
            sonuc.OnbellektenMi = onbellekten;
            return sonuc;
        }

        private async Task<string> IstekGonderAsync(byte[] veri, int motor, bool kelimeKutulari, CancellationToken iptal)
        {
            using var form = new MultipartFormDataContent();
            var dosya = new ByteArrayContent(veri);
            dosya.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            form.Add(dosya, "file", "ek16.jpg");
            form.Add(new StringContent(_ayarlar.Dil), "language");
            form.Add(new StringContent(motor.ToString()), "OCREngine");
            form.Add(new StringContent(kelimeKutulari ? "true" : "false"), "isOverlayRequired");
            form.Add(new StringContent("true"), "scale");
            form.Add(new StringContent("JPG"), "filetype");

            using var istek = new HttpRequestMessage(HttpMethod.Post, _ayarlar.Adres) { Content = form };
            istek.Headers.Add("apikey", _ayarlar.ApiKey);

            // Her istek en fazla ZamanAsimiSaniye bekler; çağıranın iptali ayrı tutulur
            using var sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
            sure.CancelAfter(TimeSpan.FromSeconds(_ayarlar.ZamanAsimiSaniye));
            try
            {
                using var cevap = await _http.SendAsync(istek, sure.Token);
                string govde = await cevap.Content.ReadAsStringAsync(sure.Token);
                if ((int)cevap.StatusCode == 429)
                    throw new OcrHatasi("OCR servisinin istek sınırı aşıldı (HTTP 429).", servisKaynakli: true);
                if (!cevap.IsSuccessStatusCode)
                    throw new OcrHatasi($"OCR servisi HTTP {(int)cevap.StatusCode} döndürdü.", servisKaynakli: true);
                return govde;
            }
            catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
            {
                throw new OcrHatasi($"OCR servisi {_ayarlar.ZamanAsimiSaniye} saniyede cevap vermedi.", servisKaynakli: true);
            }
            catch (HttpRequestException)
            {
                throw new OcrHatasi("OCR servisine ulaşılamadı.", servisKaynakli: true);
            }
        }

        // Hata, HTTP 200 olsa bile gövdedeki IsErroredOnProcessing alanıyla bildirilir
        private static OcrSonucu CevabiCoz(string govde, double kucultmeOrani)
        {
            JsonDocument json;
            try
            {
                json = JsonDocument.Parse(govde);
            }
            catch (JsonException)
            {
                throw new OcrHatasi("OCR servisinin cevabı çözülemedi.", servisKaynakli: true);
            }

            using (json)
            {
                var kok = json.RootElement;
                if (kok.TryGetProperty("IsErroredOnProcessing", out var hataVar) && hataVar.ValueKind == JsonValueKind.True)
                    throw new OcrHatasi("OCR servisi hata döndürdü: " + HataMesaji(kok));

                var sonuc = new OcrSonucu();
                if (!kok.TryGetProperty("ParsedResults", out var sonuclar) || sonuclar.ValueKind != JsonValueKind.Array)
                    return sonuc;

                var metinler = new List<string>();
                foreach (var parca in sonuclar.EnumerateArray())
                {
                    if (parca.TryGetProperty("ParsedText", out var metin) && metin.ValueKind == JsonValueKind.String)
                        metinler.Add(metin.GetString() ?? string.Empty);

                    if (!parca.TryGetProperty("TextOverlay", out var katman) || katman.ValueKind != JsonValueKind.Object) continue;
                    if (!katman.TryGetProperty("Lines", out var satirlar) || satirlar.ValueKind != JsonValueKind.Array) continue;

                    foreach (var satir in satirlar.EnumerateArray())
                    {
                        if (!satir.TryGetProperty("Words", out var sozcukler)) continue;
                        foreach (var s in sozcukler.EnumerateArray())
                        {
                            sonuc.Kelimeler.Add(new SayfaKelimesi
                            {
                                Metin = s.GetProperty("WordText").GetString() ?? string.Empty,
                                Bolge = new Rect(
                                    (int)(Sayi(s, "Left") / kucultmeOrani),
                                    (int)(Sayi(s, "Top") / kucultmeOrani),
                                    (int)(Sayi(s, "Width") / kucultmeOrani),
                                    (int)(Sayi(s, "Height") / kucultmeOrani))
                            });
                        }
                    }
                }

                sonuc.Metin = string.Join("\n", metinler);
                return sonuc;
            }
        }

        // ErrorMessage dokümanda metin, uygulamada bazen dizi olarak gelir; ikisi de karşılanır
        private static string HataMesaji(JsonElement kok)
        {
            if (!kok.TryGetProperty("ErrorMessage", out var m)) return "bilinmeyen hata";
            return m.ValueKind switch
            {
                JsonValueKind.String => m.GetString() ?? "",
                JsonValueKind.Array => string.Join(" ", m.EnumerateArray().Select(x => x.ToString())),
                _ => m.ToString()
            };
        }

        // Sayılar bazen metin olarak ("12") gelebilir
        private static double Sayi(JsonElement e, string ad)
        {
            var d = e.GetProperty(ad);
            return d.ValueKind == JsonValueKind.Number ? d.GetDouble() : double.Parse(d.GetString() ?? "0", System.Globalization.CultureInfo.InvariantCulture);
        }

        // --- Önbellek: anahtar = gönderilen baytların özeti + motor + kutu isteği + dil ---

        private string OnbellekKlasoru() => string.IsNullOrWhiteSpace(_ayarlar.OnbellekKlasoru)
            ? Path.Combine(Path.GetTempPath(), "GorselIslemeApi", "ocr-onbellek")
            : _ayarlar.OnbellekKlasoru;

        private string OnbellekAnahtari(byte[] veri, int motor, bool kelimeKutulari)
        {
            string ozet = Convert.ToHexString(SHA256.HashData(veri));
            return $"{ozet}_m{motor}_{(kelimeKutulari ? "k" : "d")}_{_ayarlar.Dil}";
        }

        private string? OnbellektenOku(string anahtar)
        {
            string yol = Path.Combine(OnbellekKlasoru(), anahtar + ".json");
            try
            {
                return File.Exists(yol) ? File.ReadAllText(yol) : null;
            }
            catch (IOException)
            {
                return null;
            }
        }

        private void OnbellegeYaz(string anahtar, string govde)
        {
            try
            {
                Directory.CreateDirectory(OnbellekKlasoru());
                File.WriteAllText(Path.Combine(OnbellekKlasoru(), anahtar + ".json"), govde);
            }
            catch (IOException)
            {
                // Önbellek yazılamazsa okuma yine de devam eder
            }
        }

        public static byte[] Sikistir(Mat gri, int maksimumBayt, out double kucultmeOrani)
        {
            kucultmeOrani = 1.0;
            Mat calisilan = gri;
            try
            {
                while (true)
                {
                    foreach (int kalite in new[] { 85, 70, 55, 40 })
                    {
                        Cv2.ImEncode(".jpg", calisilan, out byte[] veri, new ImageEncodingParam(ImwriteFlags.JpegQuality, kalite));
                        if (veri.Length <= maksimumBayt) return veri;
                    }

                    kucultmeOrani *= 0.8;
                    var kucuk = new Mat();
                    Cv2.Resize(gri, kucuk, new Size((int)(gri.Width * kucultmeOrani), (int)(gri.Height * kucultmeOrani)), 0, 0, InterpolationFlags.Area);
                    if (!ReferenceEquals(calisilan, gri)) calisilan.Dispose();
                    calisilan = kucuk;

                    if (kucultmeOrani < 0.2) throw new OcrHatasi("Görüntü 1 MB sınırına küçültülemedi.");
                }
            }
            finally
            {
                if (!ReferenceEquals(calisilan, gri)) calisilan.Dispose();
            }
        }
    }
}
