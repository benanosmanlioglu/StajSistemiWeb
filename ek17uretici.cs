using System;
using System.IO;
using System.Text;

      // 'Tamamlandı' statüsüne geçen başvurular için resmi Ek-17 Staj Kabul/Değerlendirme
      // belgesini otomatik olarak üreten ve diske kaydeden servis sınıfıdır.
namespace StajSistemi.Modeller
{
    
    public class Ek17Uretici
    {
        
        public bool BelgeUret(
            Ek16Belgesi belge,
            Ogrenci ogrenci,
            FirmaBilgisi firma,
            string cikisKlasoru,
            out Ek17Belgesi uretilenEk17)
        {
            uretilenEk17 = null;

            if (belge == null || ogrenci == null)
            {
                Console.WriteLine("[HATA] Belge veya Öğrenci bilgisi boş olamaz.");
                return false;
            }

            
            if (belge.Durum != BelgeStatusu.Tamamlandi)
            {
                Console.WriteLine($"[ENGEL] Ek-17 üretilemez! Belgenin statüsü 'Tamamlandı' olmalıdır. (Mevcut Durum: {belge.Durum})");
                return false;
            }

            
            uretilenEk17 = new Ek17Belgesi(belge, ogrenci, firma);

            
            if (!Directory.Exists(cikisKlasoru))
            {
                Directory.CreateDirectory(cikisKlasoru);
            }

            string dosyaAdi = $"Ek17_{ogrenci.OgrenciNo}_{DateTime.Now:yyyyMMddHHmmss}.txt";
            uretilenEk17.UretilenDosyaYolu = Path.Combine(cikisKlasoru, dosyaAdi);

            
            var sb = new StringBuilder();
            sb.AppendLine("================================================================================");
            sb.AppendLine("                   T.C. KOCAELİ ÜNİVERSİTESİ");
            sb.AppendLine("               BİLGİSAYAR VE BİLİŞİM BİLİMLERİ FAKÜLTESİ");
            sb.AppendLine("                 YAZILIM MÜHENDİSLİĞİ BÖLÜM BAŞKANLIĞI");
            sb.AppendLine("                      EK-17 STAJ DEĞERLENDİRME FORMU");
            sb.AppendLine("================================================================================");
            sb.AppendLine($"Belge Kayıt No      : {uretilenEk17.BelgeId}");
            sb.AppendLine($"Belge Üretim Tarihi : {uretilenEk17.UretimTarihi:dd.MM.yyyy HH:mm}");
            sb.AppendLine($"Başvuru Statüsü     : {belge.Durum}");
            sb.AppendLine("--------------------------------------------------------------------------------");
            sb.AppendLine("1. ÖĞRENCİ BİLGİLERİ");
            sb.AppendLine($"   Adı Soyadı       : {uretilenEk17.OgrenciAdSoyad}");
            sb.AppendLine($"   Öğrenci Numarası : {uretilenEk17.OgrenciNo}");
            sb.AppendLine($"   T.C. Kimlik No   : {uretilenEk17.TCKimlikNo}");
            sb.AppendLine($"   Bölümü           : {uretilenEk17.Bolum}");
            sb.AppendLine($"   Öğretim Yılı     : {ogrenci.Ek16TeslimYili ?? "2025-2026"}");
            sb.AppendLine($"   E-Posta / Tel    : {ogrenci.Eposta} / {ogrenci.Telefon}");
            sb.AppendLine("--------------------------------------------------------------------------------");
            sb.AppendLine("2. STAJ YAPILAN KURUM BİLGİLERİ");
            sb.AppendLine($"   Firma Ünvanı     : {uretilenEk17.FirmaAdi}");
            sb.AppendLine($"   Vergi Kimlik No  : {firma?.VergiNo ?? "Belirtilmedi"}");
            sb.AppendLine($"   Sektör / Yetkili : {firma?.Sektor ?? "Bilişim"} / {firma?.YetkiliKisiAdi ?? "Yetkili"}");
            sb.AppendLine("--------------------------------------------------------------------------------");
            sb.AppendLine("3. STAJ DÖNEMİ VE DEĞERLENDİRME BİLGİLERİ");
            sb.AppendLine($"   Başlangıç Tarihi : {uretilenEk17.StajBaslangicTarihi:dd.MM.yyyy}");
            sb.AppendLine($"   Bitiş Tarihi     : {uretilenEk17.StajBitisTarihi:dd.MM.yyyy}");
            sb.AppendLine($"   Kabul Edilen Gün : {uretilenEk17.KabulEdilenGunSayisi} İş Günü");
            sb.AppendLine("   Staj Sonuç Notu  : BAŞARILI (Sistem tarafından doğrulanmış ve kilitlenmiştir)");
            sb.AppendLine("--------------------------------------------------------------------------------");
            sb.AppendLine("4. KOMİSYON VE BÖLÜM ONAYI");
            sb.AppendLine("   İşbu belge, yukarıda bilgileri yer alan öğrencinin staj evraklarının");
            sb.AppendLine("   ve denetim kriterlerinin eksiksiz tamamlanması üzerine dijital olarak üretilmiştir.");
            sb.AppendLine("\n   Staj Komisyon Başkanı                    Bölüm Başkanı");
            sb.AppendLine("         [ İMZA / MÜHÜR ]                         [ ONAY ]");
            sb.AppendLine("================================================================================\n");

            
            File.WriteAllText(uretilenEk17.UretilenDosyaYolu, sb.ToString(), Encoding.UTF8);

            Console.WriteLine($"[BAŞARILI] Ek-17 belgesi üretildi ve diske kaydedildi -> {uretilenEk17.UretilenDosyaYolu}");
            return true;
        }
    }
}