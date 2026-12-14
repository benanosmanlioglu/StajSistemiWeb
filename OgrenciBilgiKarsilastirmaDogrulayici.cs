using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using StajSistemi.Modeller;

namespace StajSistemi.Dogrulama.Kurallar
{
    // 4.3: Ek-16'daki öğrenci bilgilerinin hepsi öğrencinin hesap oluştururken girdiği bilgilerle karşılaştırılır.
    // Her uyuşmazlık raporda ayrı bir satır olarak görünür. (Admin'in veri setiyle karşılaştırma ayrıdır: VeriSetiKarsilastirici.)
    // Belge görüntüden (OCR) okunduysa 1-2 karakterlik fark hata sayılmaz: OCR harf karıştırmış olabilir,
    // "elle kontrol gerekli" uyarısı verilir. .docx ve metinli PDF'te her fark hatadır.
    public class OgrenciBilgiKarsilastirmaDogrulayici : IKuralDenetleyici
    {
        public string KuralAdi => "Öğrenci Bilgileri - Hesap Bilgileriyle Karşılaştırma";

        // Biçime uymadığı için okunamayan OCR TC'si hesaptaki TC'den en fazla bu kadar farklıysa hesaptaki TC kabul edilir
        public const int OcrTcEslesmeToleransi = 1;

        // Kurallardan önce çağrılır (DogrulamaMotoru): OCR TC'yi kısmen okuduysa (ör. 10 hane) ham değer hesaptaki
        // TC ile karşılaştırılır. Hesaptaki TC algoritmaya uyuyor ve fark en fazla 1 karakterse hesaptaki TC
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
            int uzaklik = AlanKarsilastirici.DuzenlemeUzakligi(okunanTc, kayittakiTc);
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
                return KuralSonucu.HataliSonuc(KuralAdi, "Öğrenci hesabı bulunamadı.");

            var hatalar = new List<string>();
            var elleKontrol = new List<string>(); // belgeden okunamayan alanlar: hata değil
            var ocrSupheli = new List<string>();  // OCR ile okunup hesaptakinden 1-2 karakter farklı alanlar: hata değil
            bool ocr = belge.GoruntudenOkunduMu;

            void Karsilastir(string alanAdi, string? belgedeki, string? hesaptaki, Func<string, string> normallestir) =>
                AlanKarsilastirici.MetinKarsilastir(hatalar, ocr ? ocrSupheli : null, alanAdi, belgedeki, hesaptaki, normallestir, "hesapta");

            // Belgeden okunamayan alan karşılaştırılmaz, elle kontrol listesine yazılır
            bool Okunamadi(string anahtar, string alanAdi)
            {
                if (!belge.OkunamadiMi(anahtar)) return false;
                if (!elleKontrol.Contains(alanAdi)) elleKontrol.Add(alanAdi);
                return true;
            }

            // Metin alanları: belgede boşsa ayrı mesaj, doluysa normalize edilip karşılaştırılır
            if (!Okunamadi("AdSoyad", "Ad soyad"))
                Karsilastir("Ad soyad", belge.AdSoyad, $"{ogrenci.Ad} {ogrenci.Soyad}", AlanKarsilastirici.MetniNormallestir);
            if (!Okunamadi("TcKimlikUyruk", "T.C. / yabancı kimlik no"))
                Karsilastir("T.C. / yabancı kimlik no", belge.TcKimlikNo, ogrenci.TcKimlikNo, AlanKarsilastirici.Kirp);
            if (!Okunamadi("OgrenciNo", "Öğrenci numarası"))
                Karsilastir("Öğrenci numarası", belge.OgrenciNo, ogrenci.OgrenciNo, AlanKarsilastirici.Kirp);
            if (!Okunamadi("EpostaTelefon", "E-posta / telefon"))
            {
                Karsilastir("E-posta", belge.OgrenciEposta, ogrenci.Eposta, AlanKarsilastirici.EpostayiNormallestir);
                // Telefon biçimi IletisimBilgisiDogrulayici'de denetlenir; burada sadece numaranın kendisi karşılaştırılır
                Karsilastir("Telefon", belge.OgrenciTelefonu, ogrenci.Telefon, AlanKarsilastirici.TelefonuNormallestir);
            }
            if (!Okunamadi("IkametgahAdresi", "İkametgâh adresi"))
                Karsilastir("İkametgâh adresi", belge.OgrenciAdresi, ogrenci.Adres, AlanKarsilastirici.AdresiNormallestir);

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
                    hatalar.Add($"Doğum tarihi: belgede {belge.DogumTarihi:dd.MM.yyyy}, hesapta {ogrenci.DogumTarihi:dd.MM.yyyy}.");
            }

            // Sağlık yardım statüsü (1-6)
            if (Okunamadi("SaglikYardimStatusu", "Sağlık yardım statüsü")) { }
            else if (belge.SaglikYardimStatusu == null)
                hatalar.Add("Sağlık yardım statüsü: belgede hiçbir seçenek işaretlenmemiş.");
            else if (belge.SaglikYardimStatusu == 0)
                hatalar.Add("Sağlık yardım statüsü: belgede birden fazla seçenek işaretlenmiş.");
            else if (belge.SaglikYardimStatusu != ogrenci.SaglikYardimStatusu)
                hatalar.Add($"Sağlık yardım statüsü: belgede {belge.SaglikYardimStatusu}, hesapta {ogrenci.SaglikYardimStatusu}.");

            // Daha önce yapılan staj gün sayısı
            if (Okunamadi("OncekiStajGunu", "Daha önce yapılan staj gün sayısı")) { }
            else if (belge.OncekiStajGunu == null)
                hatalar.Add("Daha önce yapılan staj gün sayısı: belgede yazılı değil veya okunamadı.");
            else if (belge.OncekiStajGunu != ogrenci.TamamlananStajGunu)
                hatalar.Add($"Daha önce yapılan staj gün sayısı: belgede {belge.OncekiStajGunu}, hesapta {ogrenci.TamamlananStajGunu}.");

            // OCR şüpheleri hata mesajına da eklenir ki admin hepsini tek yerde görsün
            var uyarilar = new List<string>();
            if (elleKontrol.Count > 0)
                uyarilar.Add("Elle kontrol gerekli (belgeden okunamadı): " + string.Join(", ", elleKontrol) + ".");
            uyarilar.AddRange(ocrSupheli);

            // Bilgi notları raporda görünür ama elle kontrol istemez (ör. OCR'ın kısmen okuduğu TC hesapla eşleşti)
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
    }
}
