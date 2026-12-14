using System;
using Microsoft.AspNetCore.Identity;

namespace StajSistemi.Modeller
{
    public abstract class Kullanici
    {
        // Bu kadar hatalı denemeden sonra hesap kilitlenir
        public const int MaksimumHataliGiris = 5;

        // ASP.NET Core'un hazır parola özetleyicisi (PBKDF2 + rastgele salt).
        // Aynı parola her seferinde farklı bir özet üretir; özetten parola geri çıkarılamaz.
        private static readonly PasswordHasher<Kullanici> ParolaOzetleyici = new();

        // Düz metin parolayı veritabanına yazılacak özete çevirir
        public static string ParolayiOzetle(string duzMetinParola)
        {
            return ParolaOzetleyici.HashPassword(null!, duzMetinParola);
        }

        public int Id {get; private set;}
        public string Eposta {get; private set;} = string.Empty;
        public string PasswordHash { get; private set; } = string.Empty;
        public string Rol { get; protected set; } = string.Empty;
        
        public int HataliGirisSayisi { get; private set; }
        public bool KilitliMi { get; private set; }
        public DateTime OlusturulmaTarihi { get; private set; }
        
        // EF Core, veritabanından okuduğu satırı nesneye çevirirken bu boş
        // constructor'ı kullanır; değerleri daha sonra private set'ler üzerinden doldurur.
        protected Kullanici() { }

        protected Kullanici(int id, string eposta, string passwordHash, string rol)
        {
            this.Id = id;
            this.Eposta = eposta;
            this.PasswordHash = passwordHash;
            this.Rol = rol;
            this.HataliGirisSayisi = 0;
            this.KilitliMi = false;
            this.OlusturulmaTarihi = DateTime.UtcNow;
        }

       
        public virtual bool GirisYap(string girilenParola)
        {
            if(this.KilitliMi)
            {
                Console.WriteLine("Hesap kilitli");
                return false;
            }

            bool parolaGecerliMi = ParolaOzetiniDogrula(girilenParola, this.PasswordHash);

            if (parolaGecerliMi)
            {
                HataliGirisleriSifirla();
                return true;
            }
            else
            {
                HataliGirisSayisiniArtir();
                return false;
            }
        }

        private void HataliGirisSayisiniArtir()
        {
            HataliGirisSayisi++;
            if (HataliGirisSayisi >= MaksimumHataliGiris)
            {
                HesabiKilitle();
            }
        }

        public void HataliGirisleriSifirla()
        {
            HataliGirisSayisi = 0;
        }

        public void HesabiKilitle()
        {
            KilitliMi = true;
        }

        // Öğrenci hesap bilgilerini panelden düzeltince e-posta da değişebilir (benzersizlik sayfada denetlenir)
        public void EpostayiGuncelle(string yeniEposta)
        {
            this.Eposta = yeniEposta;
        }

        // Admin, hatalı girişlerle kilitlenen hesabı açar; deneme sayacı da sıfırlanır
        public void HesapKilidiniAc()
        {
            KilitliMi = false;
            HataliGirisSayisi = 0;
        }

        // Girilen parolayı kayıtlı özetle karşılaştırır. Parolalar düz metin olarak
        // karşılaştırılmaz; özetleyici girilen parolayı aynı salt ile özetleyip kıyaslar.
        protected virtual bool ParolaOzetiniDogrula(string girilenParola, string kayitliOzet)
        {
            if (string.IsNullOrEmpty(kayitliOzet)) return false;

            try
            {
                var sonuc = ParolaOzetleyici.VerifyHashedPassword(null!, kayitliOzet, girilenParola);
                return sonuc != PasswordVerificationResult.Failed;
            }
            catch (FormatException)
            {
                // Kayıtlı değer geçerli bir özet değilse (ör. eski düz metin parola) giriş reddedilir
                return false;
            }
        }
    }
}
