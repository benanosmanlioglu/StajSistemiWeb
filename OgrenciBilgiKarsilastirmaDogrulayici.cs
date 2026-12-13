using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using StajSistemi.Modeller;

namespace StajSistemi.Dogrulama.Kurallar
{
    // 4.3: Ek-16'daki öğrenci bilgilerinin hepsi veri tabanındaki kayıtla karşılaştırılır.
    // Her uyuşmazlık raporda ayrı bir satır olarak görünür.
    // Belge görüntüden (OCR) okunduysa 1-2 karakterlik fark hata sayılmaz: OCR harf karıştırmış olabilir,
    // "elle kontrol gerekli" uyarısı verilir. .docx ve metinli PDF'te her fark hatadır.
    public class OgrenciBilgiKarsilastirmaDogrulayici : IKuralDenetleyici
    {
        public string KuralAdi => "Öğrenci Bilgileri - Veri Tabanı Karşılaştırması";

        private static readonly CultureInfo TurkceKultur = new("tr-TR");

        // OCR ile okunan değerde bu kadar karaktere kadar fark "okuma hatası olabilir" sayılır
        public const int OcrToleransKarakter = 2;

        // Biçime uymadığı için okunamayan OCR TC'si kayıttaki TC'den en fazla bu kadar farklıysa kayıt kabul edilir
        public const int OcrTcEslesmeToleransi = 1;

        // Kurallardan önce çağrılır (DogrulamaMotoru): OCR TC'yi kısmen okuduysa (ör. 10 hane) ham değer kayıttaki
        // TC ile karşılaştırılır. Kayıttaki TC algoritmaya uyuyor ve fark en fazla 1 karakterse kayıttaki TC
        // belgeye yazılır, alan "okunamadı" olmaktan çıkar ve rapora bilgi notu düşülür. Fark büyükse dokunulmaz.
        public static void OcrTcyiKayitlaEslestir(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            const string anahtar = "TcKimlikUyruk";
            if (ogrenci == null || !belge.GoruntudenOkunduMu || !belge.OkunamadiMi(anahtar) || belge.OcrHamTc.Length == 0)
                return;

            int ayrac = belge.OcrHamTc.IndexOf('/');
            string okunanTc = Regex.Replace(ayrac < 0 ? belge.OcrHamTc : belge.OcrHamTc[..ayrac], @"\s+", "");
            string uyruk = ayrac < 0 ? string.Empty : belge.OcrHamTc[(ayrac + 1)..].Trim();
            string kayittakiTc = ogrenci.TcKimlikNo.Trim();

            if (!TcKimlikDogrulayici.AlgoritmayaUyarMi(kayittakiTc)) return;
            int uzaklik = DuzenlemeUzakligi(okunanTc, kayittakiTc);
            if (uzaklik > OcrTcEslesmeToleransi) return;

            belge.TcKimlikNo = kayittakiTc;
            if (uyruk.Length > 0) belge.Uyruk = uyruk;
            belge.OkunamayanAnahtarlar.Remove(anahtar);
            string alanAdi = Servisler.Ek16Aktarici.AlanAdi(anahtar);
            belge.OkunamayanAlanlar.RemoveAll(a => a.StartsWith(alanAdi, StringComparison.Ordinal));
            belge.TcEslesmeNotu = $"T.C. kimlik no: OCR kısmen okudu, veri tabanıyla eşleşti (okunan \"{okunanTc}\", kayıtta \"{kayittakiTc}\", {uzaklik} karakter fark).";
        }

        public KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci)
        {
            if (ogrenci == null)
                return KuralSonucu.HataliSonuc(KuralAdi, "Öğrenci kütük bilgisi bulunamadı.");

            var hatalar = new List<string>();
            var elleKontrol = new List<string>(); // belgeden okunamayan alanlar: hata değil
            var ocrSupheli = new List<string>();  // OCR ile okunup kayıttan 1-2 karakter farklı alanlar: hata değil
            bool ocr = belge.GoruntudenOkunduMu;

            void Karsilastir(string alanAdi, string? belgedeki, string? kayittaki, Func<string, string> normallestir) =>
                MetinKarsilastir(hatalar, ocr ? ocrSupheli : null, alanAdi, belgedeki, kayittaki, normallestir);

            // Belgeden okunamayan alan karşılaştırılmaz, elle kontrol listesine yazılır
            bool Okunamadi(string anahtar, string alanAdi)
            {
                if (!belge.OkunamadiMi(anahtar)) return false;
                if (!elleKontrol.Contains(alanAdi)) elleKontrol.Add(alanAdi);
                return true;
            }

            // Metin alanları: belgede boşsa ayrı mesaj, doluysa normalize edilip karşılaştırılır
            if (!Okunamadi("AdSoyad", "Ad soyad"))
                Karsilastir("Ad soyad", belge.AdSoyad, $"{ogrenci.Ad} {ogrenci.Soyad}", MetniNormallestir);
            if (!Okunamadi("TcKimlikUyruk", "T.C. / yabancı kimlik no"))
                Karsilastir("T.C. / yabancı kimlik no", belge.TcKimlikNo, ogrenci.TcKimlikNo, s => s.Trim());
            if (!Okunamadi("OgrenciNo", "Öğrenci numarası"))
                Karsilastir("Öğrenci numarası", belge.OgrenciNo, ogrenci.OgrenciNo, s => s.Trim());
            if (!Okunamadi("EpostaTelefon", "E-posta / telefon"))
            {
                Karsilastir("E-posta", belge.OgrenciEposta, ogrenci.Eposta, s => s.Trim().ToLowerInvariant());
                // Telefon biçimi IletisimBilgisiDogrulayici'de denetlenir; burada sadece numaranın kendisi karşılaştırılır
                Karsilastir("Telefon", belge.OgrenciTelefonu, ogrenci.Telefon, TelefonuNormallestir);
            }
            if (!Okunamadi("IkametgahAdresi", "İkametgâh adresi"))
                Karsilastir("İkametgâh adresi", belge.OgrenciAdresi, ogrenci.Adres, AdresiNormallestir);

            // Doğum tarihi
            if (Okunamadi("DogumTarihi", "Doğum tarihi")) { }
            else if (belge.DogumTarihi == null)
                hatalar.Add("Doğum tarihi: belgede yazılı değil veya okunamadı.");
            else if (belge.DogumTarihi.Value.Date != ogrenci.DogumTarihi.Date)
            {
                // OCR'da tarih de metin gibi karşılaştırılır: 15.05.2005 / 15.05.2003 → 1 karakter fark
                if (ocr)
                    Karsilastir("Doğum tarihi", $"{belge.DogumTarihi:dd.MM.yyyy}", $"{ogrenci.DogumTarihi:dd.MM.yyyy}", s => s);
                else
                    hatalar.Add($"Doğum tarihi: belgede {belge.DogumTarihi:dd.MM.yyyy}, kayıtta {ogrenci.DogumTarihi:dd.MM.yyyy}.");
            }

            // Sağlık yardım statüsü (1-6)
            if (Okunamadi("SaglikYardimStatusu", "Sağlık yardım statüsü")) { }
            else if (belge.SaglikYardimStatusu == null)
                hatalar.Add("Sağlık yardım statüsü: belgede hiçbir seçenek işaretlenmemiş.");
            else if (belge.SaglikYardimStatusu == 0)
                hatalar.Add("Sağlık yardım statüsü: belgede birden fazla seçenek işaretlenmiş.");
            else if (belge.SaglikYardimStatusu != ogrenci.SaglikYardimStatusu)
                hatalar.Add($"Sağlık yardım statüsü: belgede {belge.SaglikYardimStatusu}, kayıtta {ogrenci.SaglikYardimStatusu}.");

            // Daha önce yapılan staj gün sayısı
            if (Okunamadi("OncekiStajGunu", "Daha önce yapılan staj gün sayısı")) { }
            else if (belge.OncekiStajGunu == null)
                hatalar.Add("Daha önce yapılan staj gün sayısı: belgede yazılı değil veya okunamadı.");
            else if (belge.OncekiStajGunu != ogrenci.TamamlananStajGunu)
                hatalar.Add($"Daha önce yapılan staj gün sayısı: belgede {belge.OncekiStajGunu}, kayıtta {ogrenci.TamamlananStajGunu}.");

            // OCR şüpheleri hata mesajına da eklenir ki admin hepsini tek yerde görsün
            var uyarilar = new List<string>();
            if (elleKontrol.Count > 0)
                uyarilar.Add("Elle kontrol gerekli (belgeden okunamadı): " + string.Join(", ", elleKontrol) + ".");
            uyarilar.AddRange(ocrSupheli);

            // Bilgi notları raporda görünür ama elle kontrol istemez (ör. OCR'ın kısmen okuduğu TC kayıtla eşleşti)
            var bilgiNotlari = new List<string>();
            if (belge.TcEslesmeNotu.Length > 0) bilgiNotlari.Add("Bilgi: " + belge.TcEslesmeNotu);

            if (hatalar.Count > 0)
                return KuralSonucu.HataliSonuc(KuralAdi, string.Join("\n", hatalar.Concat(uyarilar).Concat(bilgiNotlari).Select(h => "• " + h)));
            if (uyarilar.Count == 0 && bilgiNotlari.Count == 0)
                return KuralSonucu.BasariliSonuc(KuralAdi);

            var sonuc = KuralSonucu.UyariSonucu(KuralAdi, string.Join("\n", uyarilar.Concat(bilgiNotlari).Select(u => "• " + u)));
            sonuc.ElleKontrolGerekli = uyarilar.Count > 0;
            return sonuc;
        }

        // ocrSupheli null değilse (belge OCR ile okunduysa) 1-2 karakterlik fark hata yerine şüpheli listesine yazılır
        private static void MetinKarsilastir(List<string> hatalar, List<string>? ocrSupheli, string alanAdi,
                                             string? belgedeki, string? kayittaki, Func<string, string> normallestir)
        {
            if (string.IsNullOrWhiteSpace(belgedeki))
            {
                hatalar.Add($"{alanAdi}: belgede yazılı değil veya okunamadı.");
                return;
            }

            string belgeNormal = normallestir(belgedeki);
            string kayitNormal = normallestir(kayittaki ?? string.Empty);
            if (belgeNormal == kayitNormal) return;

            string fark = $"belgede \"{belgedeki.Trim()}\", kayıtta \"{kayittaki}\"";
            int uzaklik = DuzenlemeUzakligi(belgeNormal, kayitNormal);
            if (ocrSupheli != null && uzaklik <= OcrToleransKarakter)
                ocrSupheli.Add($"{alanAdi}: OCR okuma hatası olabilir, elle kontrol gerekli ({fark}, {uzaklik} karakter fark).");
            else
                hatalar.Add($"{alanAdi}: {fark}.");
        }

        // Levenshtein uzaklığı: birini diğerine çevirmek için gereken en az harf ekleme/silme/değiştirme sayısı
        public static int DuzenlemeUzakligi(string a, string b)
        {
            var onceki = new int[b.Length + 1];
            var simdiki = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) onceki[j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                simdiki[0] = i;
                for (int j = 1; j <= b.Length; j++)
                {
                    int degistirme = onceki[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                    simdiki[j] = Math.Min(degistirme, Math.Min(onceki[j] + 1, simdiki[j - 1] + 1));
                }
                (onceki, simdiki) = (simdiki, onceki);
            }
            return onceki[b.Length];
        }

        // Büyük/küçük harf (tr-TR) ve fazla boşluk farkı uyuşmazlık sayılmaz
        private static string MetniNormallestir(string metin) =>
            Regex.Replace(metin.Trim(), @"\s+", " ").ToUpper(TurkceKultur);

        // Virgül çevresindeki boşluk farkı da uyuşmazlık sayılmaz
        // Adres anahtar kelimelere göre parçalanabiliyorsa (AdresAyristirici) parçalardan tek biçim kurulur:
        // virgül, boşluk ve "Mahallesi"/"Mah." gibi yazım farkları fark sayılmaz. Parçalanamazsa
        // eskisi gibi yalnızca boşluk ve büyük/küçük harf normalize edilir.
        private static string AdresiNormallestir(string adres)
        {
            var parcalar = AdresAyristirici.Ayristir(adres);
            return parcalar.TamMi
                ? Regex.Replace(parcalar.Normal(TurkceKultur), @"\s+", " ")
                : Regex.Replace(MetniNormallestir(adres), @"\s*,\s*", ", ");
        }

        // +90 555 111 22 33, 0555 111 22 33 ve 5551112233 aynı numaradır: son 10 rakam karşılaştırılır
        private static string TelefonuNormallestir(string telefon)
        {
            string rakamlar = new string(telefon.Where(char.IsAsciiDigit).ToArray());
            return rakamlar.Length > 10 ? rakamlar[^10..] : rakamlar;
        }
    }
}
