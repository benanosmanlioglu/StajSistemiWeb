using System;

namespace StajSistemi.Modeller
{
    public abstract class Kullanici
    {
        public int Id {get; private set;}
        public string Eposta {get; private set;}
        public string PasswordHash { get; private set; } 
        public string Rol { get; protected set; } 
        
        public int HataliGirisSayisi { get; private set; }
        public bool KilitliMi { get; private set; }
        public DateTime OlusturulmaTarihi { get; private set; }
        
        //yapıcı fonk 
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

        //kontrol metodu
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
            if (HataliGirisSayisi >= 5)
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

        protected virtual bool ParolaOzetiniDogrula(string girilenParola, string kayitliOzet)
        {
            return girilenParola == kayitliOzet;
        }
    }
}
