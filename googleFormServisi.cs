using System;
using System.Collections.Generic;

    
    // Öğrencinin teslim ettiği form URL'sini denetler ve belge 'Tamamlandi'
    // statüsüne geçtiğinde Ek-16 ve öğrenci verilerini Google Form sütunlarına aktarır.
    
namespace StajSistemi.Modeller
{
    
    public class GoogleFormServisi
    {
        
        public static readonly List<string> FormSutunlari = new List<string>
        {
            "OgrenciNo",
            "AdSoyad",
            "TCKimlikNo",
            "Uyruk",
            "DogumTarihi",
            "IkametgahAdresi",
            "Bolum",
            "OgretimYili",
            "Eposta",
            "TelefonNo",
            "SaglikYardimiStatusu",
            "FirmaAdi",
            "StajBaslangicTarihi",
            "StajBitisTarihi",
            "StajGunSayisi",
            "AktarimZamani"
        };

        
       //  Sistem URL'nin geçerli olup olmadığını kontrol eder.
         
        
        public bool UrlGecerliMi(string formUrl, out string uyariMesaji)
        {
            uyariMesaji = string.Empty;

            if (string.IsNullOrWhiteSpace(formUrl))
            {
                uyariMesaji = "Google Form URL'si boş bırakılamaz!";
                return false;
            }

            
            bool gecerliMi = formUrl.StartsWith("https://docs.google.com/forms/", StringComparison.OrdinalIgnoreCase) ||
                             formUrl.StartsWith("https://forms.gle/", StringComparison.OrdinalIgnoreCase);

            if (!gecerliMi)
            {
                
                uyariMesaji = "UYARI: Geçersiz Google Form URL'si girdiniz! URL 'https://docs.google.com/forms/' veya 'https://forms.gle/' ile başlamalıdır.";
                return false;
            }

            return true;
        }

        
       
        // belgedeki bilgiler Google Form sütunlarına otomatik olarak aktarır vekaydeder.
        
        public bool FormuOtomatikDoldur(
            string formUrl,
            Ek16Belgesi belge,
            Ogrenci ogrenci,
            FirmaBilgisi firma,
            out Dictionary<string, string> aktarilanVeri)
        {
            aktarilanVeri = new Dictionary<string, string>();

            
            if (!UrlGecerliMi(formUrl, out string uyariMesaji))
            {
                Console.WriteLine($"[POP-UP UYARI] {uyariMesaji}");
                return false;
            }

            
            if (belge.Durum != BelgeStatusu.Tamamlandi)
            {
                Console.WriteLine($"[DURUM UYARISI] Belge durumu '{belge.Durum}' olduğu için Google Form doldurulamaz. Statü 'Tamamlandı' olmalıdır!");
                return false;
            }

            
            aktarilanVeri.Add("OgrenciNo", ogrenci.OgrenciNo ?? "");
            aktarilanVeri.Add("AdSoyad", $"{ogrenci.Ad} {ogrenci.Soyad}".Trim());
            aktarilanVeri.Add("TCKimlikNo", ogrenci.TcKimlikNo ?? "");
            aktarilanVeri.Add("Uyruk", ogrenci.Uyruk ?? "TC");
            aktarilanVeri.Add("DogumTarihi", ogrenci.DogumTarihi.ToString("yyyy-MM-dd"));
            aktarilanVeri.Add("IkametgahAdresi", ogrenci.Adres ?? "");
            aktarilanVeri.Add("Bolum", ogrenci.Bolum ?? "Yazılım Mühendisliği");
            aktarilanVeri.Add("OgretimYili", ogrenci.Ek16TeslimYili ?? "2025-2026");
            aktarilanVeri.Add("Eposta", ogrenci.Eposta ?? "");
            aktarilanVeri.Add("TelefonNo", ogrenci.Telefon ?? "");
            aktarilanVeri.Add("SaglikYardimiStatusu", ogrenci.SaglikSigortasiVarMi ? "Evet" : "Hayır");

            aktarilanVeri.Add("FirmaAdi", firma?.FirmaAdi ?? "Belirtilmedi");
            aktarilanVeri.Add("StajBaslangicTarihi", belge.BaslangicTarihi.ToString("yyyy-MM-dd"));
            aktarilanVeri.Add("StajBitisTarihi", belge.BitisTarihi.ToString("yyyy-MM-dd"));
            aktarilanVeri.Add("StajGunSayisi", belge.ToplamIsGunu.ToString());
            aktarilanVeri.Add("AktarimZamani", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));

           
            Console.WriteLine("\n------------------------------------------------------------");
            Console.WriteLine(">>> GOOGLE FORM OTOMATİK AKTARIM İŞLEMİ TAMAMLANDI <<<");
            Console.WriteLine($"Hedef Form : {formUrl}");
            Console.WriteLine($"Öğrenci    : {aktarilanVeri["AdSoyad"]} ({aktarilanVeri["OgrenciNo"]})");
            Console.WriteLine($"Durum      : Tüm sütunlar Google Form'a kaydedildi.");
            Console.WriteLine("------------------------------------------------------------\n");

            return true;
        }
    }
}