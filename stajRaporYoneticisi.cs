using System;
using System.Collections.Generic;
using System.Linq;
 
    // Sistemde biriken Ek-16 belgelerini analiz eden, statü dağılımını hesaplayan
    // ve komisyon için hata analizi raporları üreten servis sınıfıdır.
    
namespace StajSistemi.Modeller
{
    
    public class StajRaporYoneticisi
    {
        // Genel Statü Özeti Raporu
        public void GenelDurumRaporuYazdir(List<Ek16Belgesi> belgeler)
        {
            if (belgeler == null || belgeler.Count == 0)
            {
                Console.WriteLine("Raporda gösterilecek belge bulunamadı.");
                return;
            }

            int toplam = belgeler.Count;
            int yuklendi = belgeler.Count(b => b.Durum == BelgeStatusu.Yuklendi);
            int inceleniyor = belgeler.Count(b => b.Durum == BelgeStatusu.Inceleniyor);
            int hatali = belgeler.Count(b => b.Durum == BelgeStatusu.HataliVeyaEksik);
            int onaylandi = belgeler.Count(b => b.Durum == BelgeStatusu.Onaylandi);
            int tamamlandi = belgeler.Count(b => b.Durum == BelgeStatusu.Tamamlandi);

            Console.WriteLine("========================================");
            Console.WriteLine("       STAJ SİSTEMİ GENEL RAPORU        ");
            Console.WriteLine("========================================");
            Console.WriteLine($"Toplam Yüklenen Belge : {toplam}");
            Console.WriteLine($"İnceleme Bekleyenler  : {yuklendi}");
            Console.WriteLine($"İncelenmekte Olanlar  : {inceleniyor}");
            Console.WriteLine($"Hatalı / Eksik        : {hatali}");
            Console.WriteLine($"Onaylananlar          : {onaylandi}");
            Console.WriteLine($"Tamamlanan (Kilitli)  : {tamamlandi}");
            Console.WriteLine("----------------------------------------");
            
            // Başarı / Tamamlanma Oranı
            double tamamlamaOrani = ((double)tamamlandi / toplam) * 100;
            Console.WriteLine($"Süreç Başarı Oranı    : %{tamamlamaOrani:F1}");
            Console.WriteLine("========================================\n");
        }

        //  En Çok Karşılaşılan Hataların Analizi
        public void EnSikHatalariRaporla(List<Ek16Belgesi> belgeler)
        {
            if (belgeler == null || belgeler.Count == 0) return;

            
            var tumHatalar = belgeler.SelectMany(b => b.HataKayitlari).ToList();

            if (tumHatalar.Count == 0)
            {
                Console.WriteLine("Sistemde kayıtlı herhangi bir belge hatası bulunmuyor. Her şey yolunda!");
                return;
            }

            Console.WriteLine("========================================");
            Console.WriteLine("        EN ÇOK YAPILAN HATALAR          ");
            Console.WriteLine("========================================");

            
            var hataDagilimi = tumHatalar
                .GroupBy(h => h)
                .Select(grup => new { HataMetni = grup.Key, Sayi = grup.Count() })
                .OrderByDescending(x => x.Sayi);

            int sira = 1;
            foreach (var kayit in hataDagilimi)
            {
                Console.WriteLine($"{sira}. [{kayit.Sayi} Belgede] -> {kayit.HataMetni}");
                sira++;
            }
            Console.WriteLine("========================================\n");
        }

        //  Sadece Tamamlanan (Kilitlenmiş) Belgeleri Listeleme
        public List<Ek16Belgesi> TamamlananBelgeleriGetir(List<Ek16Belgesi> belgeler)
        {
            if (belgeler == null) return new List<Ek16Belgesi>();
            return belgeler.Where(b => b.Durum == BelgeStatusu.Tamamlandi && b.KilitliMi).ToList();
        }
    }
}