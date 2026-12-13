using Microsoft.EntityFrameworkCore;
using StajSistemi.Dogrulama;
using StajSistemi.Modeller;
using StajSistemi.Servisler;
using StajSistemi.Veri;

var builder = WebApplication.CreateBuilder(args);

// SQLite veritabanı bağlantısı (bağlantı cümlesi appsettings.json içinde)
builder.Services.AddDbContext<StajDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("StajDb")));


builder.Services.AddRazorPages();

// Yüklenen Ek-16 dosyalarını diskte saklayan servis (tek örnek yeterli)
builder.Services.AddSingleton<BelgeDosyaDeposu>();

// Resmi ve dini bayramlar koda gömülü değil, tatiller.json ayar dosyasından okunur
builder.Configuration.AddJsonFile("tatiller.json", optional: false, reloadOnChange: false);
builder.Services.AddSingleton(TatilTakvimi.AyarlardanOku(builder.Configuration));

// Resmi Ek-17 listesi ClosedXML ile şablondan üretilir; şablon yolu appsettings.json'da (proje klasörüne göre)
builder.Services.AddSingleton(new Ek17Uretici(Path.Combine(builder.Environment.ContentRootPath,
    builder.Configuration["Ek17:SablonYolu"] ?? Path.Combine("Ornekler", "ek17_resmi_bos.xlsx"))));

// Görüntü işleme API'si (ayrı proje: GorselIslemeApi) HttpClient ile çağrılır; adres appsettings.json'da
builder.Services.AddHttpClient<GorselIslemeIstemcisi>(istemci =>
{
    istemci.BaseAddress = new Uri(builder.Configuration["GorselIslemeApi:Adres"] ?? "http://localhost:5080/");
    istemci.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue("GorselIslemeApi:ZamanAsimiSaniye", 120));
});

// Google Form otomatik gönderimi (4.6): form sayfası okunur, formResponse adresine POST edilir
builder.Services.AddHttpClient<GoogleFormServisi>(istemci =>
{
    istemci.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue("GoogleForm:ZamanAsimiSaniye", 20));
    istemci.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (StajSistemi)");
    istemci.DefaultRequestHeaders.AcceptLanguage.ParseAdd("tr-TR");
});
builder.Services.AddScoped<GoogleFormAktarimi>();


builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); 
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Uygulama açılırken bekleyen migration'lar varsa veritabanına uygulanır
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StajDbContext>();
    db.Database.Migrate();

    // Veritabanında hiç yönetici yoksa varsayılan yönetici oluşturulur.
    // E-posta appsettings.json'daki "VarsayilanYonetici" bölümünden, parola user-secrets'tan
    // (VarsayilanYonetici:Sifre) okunur; parola depoda tutulmaz, veritabanına hash'lenerek yazılır. Id'yi veritabanı verir (0 = otomatik).
    if (!db.Yoneticiler.Any())
    {
        string eposta = builder.Configuration["VarsayilanYonetici:Eposta"] ?? "admin@kocaeli.edu.tr";
        string? sifre = builder.Configuration["VarsayilanYonetici:Sifre"];

        if (string.IsNullOrWhiteSpace(sifre))
        {
            app.Logger.LogWarning("VarsayilanYonetici:Sifre ayarı boş, yönetici oluşturulmadı. " +
                                  "Parolayı user-secrets ile girin (README > Kurulum).");
        }
        else
        {
            db.Yoneticiler.Add(new Yonetici(0, eposta, Kullanici.ParolayiOzetle(sifre)));
            db.SaveChanges();
            app.Logger.LogInformation("Varsayılan yönetici oluşturuldu: {Eposta}", eposta);
        }
    }
}


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// 403, 404 gibi durum kodlarında boş sayfa yerine /Durum/{kod} sayfası gösterilir.
// ReExecute: adres ve durum kodu (ör. 403) korunur, sadece ekrana bu sayfa basılır.
app.UseStatusCodePagesWithReExecute("/Durum/{0}");

app.UseHttpsRedirection();


app.UseStaticFiles();

app.UseRouting();


app.UseSession();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
