using Microsoft.EntityFrameworkCore;
using StajSistemi.Modeller;

namespace StajSistemi.Veri
{
    public class StajDbContext : DbContext
    {
        public StajDbContext(DbContextOptions<StajDbContext> options) : base(options) { }

        // TPH: Ogrenci ve Yonetici aynı "Kullanicilar" tablosunda tutulur
        public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
        public DbSet<Ogrenci> Ogrenciler => Set<Ogrenci>();
        public DbSet<Yonetici> Yoneticiler => Set<Yonetici>();

        public DbSet<Ek16Belgesi> Ek16Belgeleri => Set<Ek16Belgesi>();
        public DbSet<GirisLogu> GirisLoglari => Set<GirisLogu>();

        // Admin'in yüklediği öğrenci veri seti (CSV). Hesaplardan ayrıdır; yalnızca karşılaştırma için kullanılır.
        public DbSet<VeriSetiKaydi> VeriSetiKayitlari => Set<VeriSetiKaydi>();

        // Belgenin son denetimindeki kural sonuçları (admin belge detay sayfasında kural raporu olarak görünür)
        public DbSet<DogrulamaKaydi> DogrulamaKayitlari => Set<DogrulamaKaydi>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Kullanici>(e =>
            {
                e.ToTable("Kullanicilar");
                e.HasKey(k => k.Id);

                // Ayrı bir "Discriminator" kolonu yerine mevcut Rol alanı
                // hangi satırın Ogrenci, hangisinin Yonetici olduğunu belirler.
                e.HasDiscriminator(k => k.Rol)
                 .HasValue<Ogrenci>("Ogrenci")
                 .HasValue<Yonetici>("Yonetici");

                e.Property(k => k.Eposta).IsRequired().HasMaxLength(200);
                e.HasIndex(k => k.Eposta).IsUnique();
            });

            modelBuilder.Entity<Ogrenci>(e =>
            {
                e.HasIndex(o => o.OgrenciNo).IsUnique();
                // Öğrenciler hesabı kendileri açar: aynı TC ile ikinci hesap açılamaz
                e.HasIndex(o => o.TcKimlikNo).IsUnique();

                // Bir öğrencinin birden çok Ek-16 belgesi olabilir (1 - N)
                e.HasMany(o => o.YuklenenBelgeler)
                 .WithOne()
                 .HasForeignKey(b => b.OgrenciId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Ek16Belgesi>(e =>
            {
                e.ToTable("Ek16Belgeleri");
                // Enum, okunabilir olsun diye sayı yerine metin olarak saklanır
                e.Property(b => b.Durum).HasConversion<string>();
                e.Property(b => b.GoogleFormDurumu).HasConversion<string>();
                // List<DayOfWeek> ve List<string> alanları EF Core tarafından
                // otomatik olarak JSON metni şeklinde tek kolonda saklanır.
            });

            modelBuilder.Entity<VeriSetiKaydi>(e =>
            {
                e.ToTable("VeriSetiKayitlari");
                // Veri seti yeniden yüklenince kayıtlar öğrenci no'ya göre güncellenir
                e.HasIndex(v => v.OgrenciNo).IsUnique();
                e.HasIndex(v => v.TcKimlikNo);
            });

            modelBuilder.Entity<DogrulamaKaydi>(e =>
            {
                e.ToTable("DogrulamaKayitlari");
                e.HasIndex(d => d.BelgeId);
            });

            modelBuilder.Entity<GirisLogu>(e =>
            {
                e.ToTable("GirisLoglari");
                e.HasIndex(g => g.Zaman);
            });
        }
    }
}
