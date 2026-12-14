using System.Collections.Generic;
using System.Linq;
using StajSistemi.Modeller;
using StajSistemi.Dogrulama.Kurallar;

 

namespace StajSistemi.Dogrulama
{
    public class DogrulamaMotoru
    {
        
        private readonly List<IKuralDenetleyici> _kurallar;

        // Tatil listesi tatiller.json'dan okunur (TatilTakvimi) ve tarih kuralına verilir
        public DogrulamaMotoru(TatilTakvimi tatilTakvimi)
        {
            _kurallar = new List<IKuralDenetleyici>
            {
                new TcKimlikDogrulayici(),
                new OgrenciBilgiKarsilastirmaDogrulayici(),
                new OgrenciBeyaniKarsilastirmaDogrulayici(),
                new StajTarihDogrulayici(tatilTakvimi.Tarihler),
                new HaftaSonuTutarlilikDogrulayici(),
                new IsverenOnayDogrulayici(),
                new IletisimBilgisiDogrulayici(),
                new OgretimYiliDogrulayici()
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

            // OCR'ın kısmen okuduğu TC veri tabanıyla eşleşiyorsa kurallardan önce kabul edilir (4.3)
            OgrenciBilgiKarsilastirmaDogrulayici.OcrTcyiKayitlaEslestir(belge, ogrenci);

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

            // Elle kontrol isteyen bir kural varsa (okunamayan alan, OCR okuma hatası şüphesi)
            // belge otomatik onaylanmaz; "İnceleniyor" kalır, admin elle inceleyip onaylar
            if (genelBasarili && !sonuclar.Any(s => s.ElleKontrolGerekli))
            {
                belge.BelgeyiOnayla();
            }

            return (genelBasarili, sonuclar);
        }
    }
}