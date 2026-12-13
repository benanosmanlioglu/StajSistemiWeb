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

        public void Ek17BelgesiUret(Ek16Belgesi onaylananBelge)
        {
            if (onaylananBelge == null)
            {
                Console.WriteLine("Geçersiz belge.");
                return;
            }

            Console.WriteLine($"{onaylananBelge.DosyaAdi} için resmi Ek-17 belgesi üretildi.");
        }
    }
}