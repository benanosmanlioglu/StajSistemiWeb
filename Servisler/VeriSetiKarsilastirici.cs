using StajSistemi.Dogrulama.Kurallar;
using StajSistemi.Modeller;

namespace StajSistemi.Servisler
{
    public enum VeriSetiAlanSonucu
    {
        Ayni,
        Farkli,
        OcrFarki,   // belge OCR ile okundu ve fark 1-2 karakter: okuma hatası olabilir
        Okunamadi,  // alan belgeden okunamadı
        BelgedeBos
    }

    // Bir alanın belgedeki ve veri setindeki değeri
    public record VeriSetiAlani(string Alan, string Belgede, string VeriSetinde, VeriSetiAlanSonucu Sonuc, string Not = "")
    {
        public string SonucMetni => Sonuc switch
        {
            VeriSetiAlanSonucu.Ayni => "Aynı",
            VeriSetiAlanSonucu.Farkli => "Farklı",
            VeriSetiAlanSonucu.OcrFarki => "OCR farkı olabilir",
            VeriSetiAlanSonucu.Okunamadi => "Okunamadı",
            _ => "Belgede boş"
        };

        public string SatirSinifi => Sonuc switch
        {
            VeriSetiAlanSonucu.Ayni => "",
            VeriSetiAlanSonucu.Farkli or VeriSetiAlanSonucu.BelgedeBos => "table-danger",
            _ => "table-warning"
        };
    }

    // Belgenin veri setindeki kayıtla karşılaştırılması (yalnızca admin bilgisi; belgenin durumunu değiştirmez)
    public class VeriSetiKarsilastirmasi
    {
        public VeriSetiKaydi? Kayit { get; init; }

        // Kaydın nasıl bulunduğu, ör. "belgedeki öğrenci no ile"
        public string Eslesme { get; init; } = string.Empty;
        public List<VeriSetiAlani> Alanlar { get; init; } = new();

        public bool Bulundu => Kayit != null;
        public int FarkSayisi => Alanlar.Count(a => a.Sonuc is VeriSetiAlanSonucu.Farkli or VeriSetiAlanSonucu.BelgedeBos);
        public int ElleKontrolSayisi => Alanlar.Count(a => a.Sonuc is VeriSetiAlanSonucu.OcrFarki or VeriSetiAlanSonucu.Okunamadi);

        // Listede gösterilen kısa sonuç ve filtre değeri
        public string Ozet => !Bulundu ? "Veri setinde bulunamadı"
            : FarkSayisi > 0 ? $"{FarkSayisi} fark"
            : ElleKontrolSayisi > 0 ? $"Uyuşuyor ({ElleKontrolSayisi} elle kontrol)"
            : "Uyuşuyor";

        public string FiltreDegeri => !Bulundu ? "bulunamadi" : FarkSayisi > 0 ? "fark" : "uyusuyor";

        public string RozetSinifi => !Bulundu ? "bg-secondary"
            : FarkSayisi > 0 ? "bg-danger"
            : ElleKontrolSayisi > 0 ? "bg-warning text-dark"
            : "bg-success";
    }

    // Admin arayüzü: belgeden okunanlar, admin'in yüklediği veri setindeki kayıtla karşılaştırılır.
    // Kayıt önce belgedeki öğrenci no, sonra belgedeki kimlik no ile aranır. İkisi de belgeden okunamadıysa
    // öğrencinin hesabındaki öğrenci no kullanılır (sayfada belirtilir). Normalleştirme ve OCR toleransı 4.3 ile aynıdır.
    // Sonuç saklanmaz; sayfa her açıldığında hesaplanır, böylece veri seti yeniden yüklenince hemen güncellenir.
    public static class VeriSetiKarsilastirici
    {
        public static VeriSetiKarsilastirmasi Karsilastir(Ek16Belgesi belge, Ogrenci ogrenci, IReadOnlyCollection<VeriSetiKaydi> veriSeti)
        {
            var kayit = KayitBul(belge, ogrenci, veriSeti, out string eslesme);
            if (kayit == null)
                return new VeriSetiKarsilastirmasi { Eslesme = eslesme };

            bool ocr = belge.GoruntudenOkunduMu;
            var alanlar = new List<VeriSetiAlani>();

            void Ekle(string alan, string anahtar, string? belgedeki, string verisetindeki, Func<string, string> normallestir, bool ocrToleransi = true)
            {
                if (Ek16Aktarici.OkunamadiMi(belge, anahtar))
                {
                    alanlar.Add(new VeriSetiAlani(alan, "", verisetindeki, VeriSetiAlanSonucu.Okunamadi));
                    return;
                }

                var (durum, uzaklik) = AlanKarsilastirici.Karsilastir(belgedeki, verisetindeki, normallestir, ocr && ocrToleransi);
                var sonuc = durum switch
                {
                    KarsilastirmaDurumu.Ayni => VeriSetiAlanSonucu.Ayni,
                    KarsilastirmaDurumu.OcrFarki => VeriSetiAlanSonucu.OcrFarki,
                    KarsilastirmaDurumu.BelgedeBos => VeriSetiAlanSonucu.BelgedeBos,
                    _ => VeriSetiAlanSonucu.Farkli
                };
                alanlar.Add(new VeriSetiAlani(alan, belgedeki?.Trim() ?? "", verisetindeki, sonuc,
                                              sonuc == VeriSetiAlanSonucu.OcrFarki ? $"{uzaklik} karakter fark" : ""));
            }

            Ekle("Ad soyad", "AdSoyad", belge.AdSoyad, $"{kayit.Ad} {kayit.Soyad}", AlanKarsilastirici.MetniNormallestir);
            Ekle("T.C. / yabancı kimlik no", "TcKimlikUyruk", belge.TcKimlikNo, kayit.TcKimlikNo, AlanKarsilastirici.Kirp);
            Ekle("Öğrenci numarası", "OgrenciNo", belge.OgrenciNo, kayit.OgrenciNo, AlanKarsilastirici.Kirp);
            Ekle("Doğum tarihi", "DogumTarihi", belge.DogumTarihi?.ToString("dd.MM.yyyy"), kayit.DogumTarihi.ToString("dd.MM.yyyy"), s => s);
            Ekle("E-posta", "EpostaTelefon", belge.OgrenciEposta, kayit.Eposta, AlanKarsilastirici.EpostayiNormallestir);
            Ekle("Telefon", "EpostaTelefon", belge.OgrenciTelefonu, kayit.Telefon, AlanKarsilastirici.TelefonuNormallestir);
            Ekle("İkametgâh adresi", "IkametgahAdresi", belge.OgrenciAdresi, kayit.Adres, AlanKarsilastirici.AdresiNormallestir);

            // Kutu işareti ve gün sayısı OCR harf hatası değildir: birebir karşılaştırılır (4.3'teki gibi)
            string saglik = belge.SaglikYardimStatusu switch { null => "", 0 => "birden fazla işaretli", var s => s.ToString()! };
            Ekle("Sağlık yardım statüsü", "SaglikYardimStatusu", saglik, kayit.SaglikYardimStatusu.ToString(), AlanKarsilastirici.Kirp, ocrToleransi: false);
            Ekle("Daha önce yapılan staj gün sayısı", "OncekiStajGunu", belge.OncekiStajGunu?.ToString(), kayit.TamamlananStajGunu.ToString(),
                 AlanKarsilastirici.Kirp, ocrToleransi: false);

            // Ek-16'da bölüm alanı yok: öğrencinin hesabındaki bölüm karşılaştırılır
            bool bolumAyni = AlanKarsilastirici.MetniNormallestir(ogrenci.Bolum) == AlanKarsilastirici.MetniNormallestir(kayit.Bolum);
            alanlar.Add(new VeriSetiAlani("Bölüm", ogrenci.Bolum, kayit.Bolum,
                                          bolumAyni ? VeriSetiAlanSonucu.Ayni : VeriSetiAlanSonucu.Farkli,
                                          "Ek-16'da yok; öğrencinin hesabındaki bölüm"));

            return new VeriSetiKarsilastirmasi { Kayit = kayit, Eslesme = eslesme, Alanlar = alanlar };
        }

        private static VeriSetiKaydi? KayitBul(Ek16Belgesi belge, Ogrenci ogrenci, IReadOnlyCollection<VeriSetiKaydi> veriSeti, out string eslesme)
        {
            string belgedekiNo = Ek16Aktarici.OkunamadiMi(belge, "OgrenciNo") ? "" : belge.OgrenciNo.Trim();
            string belgedekiTc = Ek16Aktarici.OkunamadiMi(belge, "TcKimlikUyruk") ? "" : belge.TcKimlikNo.Trim();

            if (belgedekiNo.Length > 0 && veriSeti.FirstOrDefault(v => v.OgrenciNo == belgedekiNo) is { } noIle)
            {
                eslesme = "belgedeki öğrenci no ile";
                return noIle;
            }
            if (belgedekiTc.Length > 0 && veriSeti.FirstOrDefault(v => v.TcKimlikNo == belgedekiTc) is { } tcIle)
            {
                eslesme = "belgedeki kimlik no ile";
                return tcIle;
            }
            if (belgedekiNo.Length == 0 && belgedekiTc.Length == 0
                && veriSeti.FirstOrDefault(v => v.OgrenciNo == ogrenci.OgrenciNo) is { } hesapIle)
            {
                eslesme = "hesaptaki öğrenci no ile (belgede öğrenci no ve kimlik no okunamadı)";
                return hesapIle;
            }

            eslesme = belgedekiNo.Length == 0 && belgedekiTc.Length == 0
                ? "belgede öğrenci no ve kimlik no okunamadı; hesaptaki öğrenci no da veri setinde yok"
                : $"belgedeki öğrenci no ({(belgedekiNo.Length > 0 ? belgedekiNo : "-")}) ve kimlik no ({(belgedekiTc.Length > 0 ? belgedekiTc : "-")}) veri setinde yok";
            return null;
        }
    }
}
