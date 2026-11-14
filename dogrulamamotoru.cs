using System.Collections.Generic;
using StajSistemi.Modeller;
using StajSistemi.Dogrulama.Kurallar;

 

namespace StajSistemi.Dogrulama
{
    public class DogrulamaMotoru
    {
        // Polymorphism: Ortak sözleşmeye (IKuralDenetleyici) uyan tüm sınıflar tek listede tutulur
        private readonly List<IKuralDenetleyici> _kurallar;

        public DogrulamaMotoru()
        {
            _kurallar = new List<IKuralDenetleyici>
            {
                new TcKimlikDogrulayici(),
                new StajTarihDogrulayici(),
                new MuhendisUnvanDogrulayici()
            };
        }

        public void KuralEkle(IKuralDenetleyici yeniKural)
        {
            _kurallar.Add(yeniKural);
        }

        public (bool GenelBasarili, List<KuralSonucu> Sonuclar) BelgeyiDenetle(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            var sonuclar = new List<KuralSonucu>();
            bool genelBasarili = true;

            belge.HatalariTemizle();

            foreach (var kural in _kurallar)
            {
                KuralSonucu sonuc = kural.Dogrula(belge, ogrenci);
                sonuclar.Add(sonuc);

                if (!sonuc.Basarili)
                {
                    genelBasarili = false;
                    belge.HataEkle($"[{sonuc.KuralAdi}] {sonuc.HataMesaji}");
                }
            }

            if (genelBasarili)
            {
                belge.BelgeyiOnayla();
            }

            return (genelBasarili, sonuclar);
        }
    }
}