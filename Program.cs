var builder = WebApplication.CreateBuilder(args);

// 1. Razor Pages ve Oturum (Session) Servisleri
builder.Services.AddRazorPages();

// Oturum verilerini RAM'de tutmak için bellek önbelleği ve Session ayarları
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // 30 dk hareketsiz kalırsa oturumu kapatır
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// 2. HTTP İstek Hattı (Pipeline)
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// CSS, JS ve resim dosyalarını sunabilmesi için
app.UseStaticFiles();

app.UseRouting();

// ÖNEMLİ: UseSession, UseRouting ile UseAuthorization arasında olmalıdır!
app.UseSession();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
