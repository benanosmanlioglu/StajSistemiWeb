using GorselIslemeApi.Goruntu;
using GorselIslemeApi.Modeller;
using GorselIslemeApi.Okuyucular;
using GorselIslemeApi.Servisler;

// Görüntü işleme API'si: Ek-16 belgesini alır, alanları okur, JSON olarak döndürür.
// Web sitesi (StajSistemiWeb) bu servisi HttpClient ile çağırır.
var builder = WebApplication.CreateBuilder(args);

// Şablon (tablo yapısı, bölge koordinatları, eşikler) ayrı ayar dosyasında durur
builder.Configuration.AddJsonFile("sablon.json", optional: false, reloadOnChange: true);
builder.Services.Configure<SablonAyarlari>(builder.Configuration.GetSection("Sablon"));

// OCR ayarları; ApiKey user-secrets'tan gelir (Development ortamında otomatik okunur)
builder.Services.Configure<OcrAyarlari>(builder.Configuration.GetSection("OcrSpace"));
// Her OCR isteğinin kendi zaman aşımı OcrSpace:ZamanAsimiSaniye ile ayrıca uygulanır (varsayılan 20 sn)
builder.Services.AddHttpClient<OcrSpaceIstemcisi>(c => c.Timeout = TimeSpan.FromSeconds(60));

builder.Services.AddSingleton<GoruntuAnalizcisi>();
builder.Services.AddSingleton<DocxBelgeOkuyucu>();
builder.Services.AddTransient<OcrBelgeOkuyucu>();
builder.Services.AddTransient<DocBelgeOkuyucu>();
builder.Services.AddTransient<PdfBelgeOkuyucu>();

// Uzantıya göre okuyucu seçimi için hepsi IBelgeOkuyucu olarak da kayıtlı
builder.Services.AddTransient<IBelgeOkuyucu>(sp => sp.GetRequiredService<DocxBelgeOkuyucu>());
builder.Services.AddTransient<IBelgeOkuyucu>(sp => sp.GetRequiredService<DocBelgeOkuyucu>());
builder.Services.AddTransient<IBelgeOkuyucu>(sp => sp.GetRequiredService<PdfBelgeOkuyucu>());
builder.Services.AddTransient<IBelgeOkuyucu>(sp => sp.GetRequiredService<OcrBelgeOkuyucu>());

var app = builder.Build();

const long MaksimumDosyaBoyutu = 10 * 1024 * 1024; // web sitesindeki sınırla aynı

app.MapGet("/", () => Results.Ok(new { Servis = "GorselIslemeApi", Durum = "çalışıyor" }));

// POST /analiz  (multipart/form-data, alan adı: "dosya")
app.MapPost("/analiz", async (IFormFile? dosya, IEnumerable<IBelgeOkuyucu> okuyucular, ILogger<Program> gunluk, CancellationToken iptal) =>
{
    if (dosya == null || dosya.Length == 0)
        return Results.BadRequest(HataSonucu("Dosya gönderilmedi (form alanı: \"dosya\")."));

    if (dosya.Length > MaksimumDosyaBoyutu)
        return Results.BadRequest(HataSonucu("Dosya boyutu en fazla 10 MB olabilir."));

    string uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
    var okuyucu = okuyucular.FirstOrDefault(o => o.Uzantilar.Contains(uzanti));
    if (okuyucu == null)
        return Results.BadRequest(HataSonucu($"Desteklenmeyen dosya türü: {uzanti}"));

    byte[] icerik;
    using (var bellek = new MemoryStream())
    {
        await dosya.CopyToAsync(bellek, iptal);
        icerik = bellek.ToArray();
    }

    try
    {
        var sonuc = await okuyucu.OkuAsync(icerik, iptal);
        gunluk.LogInformation("{Dosya} analiz edildi ({Kaynak}): {Okunan} alan okundu, {Okunamayan} alan okunamadı",
                              dosya.FileName, sonuc.Kaynak, sonuc.OkunanAlanlar.Count, sonuc.OkunamayanAlanlar.Count);
        return Results.Ok(sonuc);
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        // Beklenmeyen hata servis dışına ayrıntı sızdırmadan JSON olarak döner
        gunluk.LogError(ex, "{Dosya} analiz edilirken hata", dosya.FileName);
        return Results.Json(HataSonucu("Belge analiz edilirken beklenmeyen bir hata oluştu."), statusCode: 500);
    }
})
.DisableAntiforgery();

app.Run();

static AnalizSonucu HataSonucu(string mesaj)
{
    var sonuc = new AnalizSonucu { BelgeOkunabildi = false };
    sonuc.Hatalar.Add(mesaj);
    return sonuc;
}
