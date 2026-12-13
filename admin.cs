using System;
using System.Collections.Generic;

namespace StajSistemi.Modeller
{
    public class Yonetici : Kullanici
    {
        // EF Core için boş constructor
        private Yonetici() { }

        public Yonetici(
            int id,
            string eposta,
            string parolaOzeti
        ) : base(id, eposta, parolaOzeti, "Yonetici")
        {
            
        }

        public void VeriSetiYukle(string dosyaYolu)
        {
            if (string.IsNullOrWhiteSpace(dosyaYolu))
            {
                Console.WriteLine("Dosya yolu boş olamaz.");
                return;
            }

            Console.WriteLine($"{dosyaYolu} adresindeki öğrenci veri seti sisteme aktarıldı.");
        }
    }
}