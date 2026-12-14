using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;


    // Admin'in yüklediği öğrenci veri seti dosyasını (CSV formatında) okuyarak VeriSetiKaydi nesnelerine
    // dönüştüren servis sınıfıdır. Veri seti hesap oluşturmaz: öğrenciler hesaplarını kendileri açar.


namespace StajSistemi.Modeller
{

    public class OgrenciVeriSetiYoneticisi
    {
        public List<VeriSetiKaydi> KayitListesi { get; private set; }

        // Yüklenemeyen her satır sebebiyle birlikte buraya eklenir.
        // Örnek: "Satır 7: TC kimlik no 11 haneli değil"
        public List<string> AtlananSatirlar { get; private set; }

        // Dosyanın tamamı okunamadığında (dosya yok, boş, zorunlu sütun eksik) sebebi
        public string? DosyaHatasi { get; private set; }

        // Dosyada bulunup okunmayan sütunlar (ör. "parolaozeti"): sayfada bilgi olarak gösterilir
        public List<string> YokSayilanSutunlar { get; private set; } = new();

        // Veri setinde şifre tutulmaz; eski biçimdeki dosyalarda bu sütunlar varsa okunmaz.
        // "id" de okunmaz: kaydın kimliğini veri tabanı verir, eşleştirme öğrenci no ile yapılır.
        private static readonly string[] YokSayilacakSutunlar = { "id", "parolaozeti", "parola", "sifre", "password" };

        // CSV'de mutlaka bulunması gereken sütunlar (BasligiTemizle'den geçmiş halleri)
        private static readonly string[] ZorunluSutunlar =
        {
            "eposta", "tckimlikno", "ogrencino", "ad", "soyad",
            "dogumtarihi", "uyruk", "bolum", "ikametgahadresi", "ek16teslimyili",
            "telefon", "tamamlananstajgunu", "saglikyardimistatusu"
        };

        // Boş bırakılamayacak sütunlar
        private static readonly string[] BosOlamazSutunlar =
        {
            "eposta", "ogrencino", "tckimlikno", "ad", "soyad"
        };

        // Kabul edilen doğum tarihi biçimleri
        private static readonly string[] TarihFormatlari = { "yyyy-MM-dd", "dd.MM.yyyy", "d.M.yyyy" };

        public OgrenciVeriSetiYoneticisi()
        {
            this.KayitListesi = new List<VeriSetiKaydi>();
            this.AtlananSatirlar = new List<string>();
        }
        private static string BasligiTemizle(string baslik)
        {
            if (string.IsNullOrWhiteSpace(baslik)) return string.Empty;

              return baslik.Trim()
                           .Trim('﻿', '​')
                           .ToLower()
                           .Replace(" ", "")
                           .Replace(".", "")
                           .Replace("_", "")
                           .Replace("-", "");
        }


        public bool CsvDosyasindanYukle(string dosyaYolu)
        {
            if (!File.Exists(dosyaYolu))
            {
                DosyaHatasi = "Belirtilen dosya bulunamadı.";
                Console.WriteLine($"Hata: Belirtilen dosya bulunamadı -> {dosyaYolu}");
                return false;
            }

            string[] satirlar;
            try
            {
                satirlar = File.ReadAllLines(dosyaYolu);
            }
            catch (Exception ex)
            {
                DosyaHatasi = $"Dosya okunamadı: {ex.Message}";
                Console.WriteLine($"Veri seti okunurken bir hata oluştu: {ex.Message}");
                return false;
            }

            if (satirlar.Length < 2)
            {
                DosyaHatasi = "CSV dosyası boş veya sadece başlıktan oluşuyor.";
                Console.WriteLine("Hata: " + DosyaHatasi);
                return false;
            }

            string[] basliklar = satirlar[0].Split(';');
            int baslikSutunSayisi = basliklar.Length;
            Dictionary<string, int> sutunHaritasi = new Dictionary<string, int>();

            for (int i = 0; i < basliklar.Length; i++)
            {
                string temizBaslik = BasligiTemizle(basliklar[i]);
                if (!string.IsNullOrEmpty(temizBaslik) && !sutunHaritasi.ContainsKey(temizBaslik))
                {
                    sutunHaritasi[temizBaslik] = i;
                }
            }

            YokSayilanSutunlar = YokSayilacakSutunlar.Where(sutunHaritasi.ContainsKey).ToList();

            // Başlıkta zorunlu sütunlardan biri yoksa hiçbir satır okunamaz; dosya reddedilir.
            var eksikSutunlar = ZorunluSutunlar.Where(s => !sutunHaritasi.ContainsKey(s)).ToList();
            if (eksikSutunlar.Count > 0)
            {
                DosyaHatasi = "Başlık satırında eksik sütun var: " + string.Join(", ", eksikSutunlar);
                Console.WriteLine("Hata: " + DosyaHatasi);
                return false;
            }

            // Aynı dosyada tekrar eden öğrenci no / e-posta kontrolü için
            var gorulenOgrenciNolar = new HashSet<string>();
            var gorulenEpostalar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 1; i < satirlar.Length; i++)
            {
                int satirNo = i + 1; // Dosyadaki gerçek satır numarası (başlık 1. satır)

                // try/catch döngünün içinde: bir satırdaki beklenmeyen hata sadece o satırı atlatır.
                try
                {
                    string satir = satirlar[i].Trim();
                    if (string.IsNullOrWhiteSpace(satir)) continue;

                    // Her hücrenin başındaki/sonundaki boşluklar temizlenir (örn. " 10000000146")
                    string[] sutunlar = satir.Split(';').Select(s => s.Trim()).ToArray();

                    List<string> hatalar = SatiriDenetle(sutunlar, baslikSutunSayisi, sutunHaritasi,
                                                         gorulenOgrenciNolar, gorulenEpostalar,
                                                         out DateTime dogumTarihi,
                                                         out int tamamlananStajGunu, out int saglikYardimStatusu);

                    if (hatalar.Count > 0)
                    {
                        AtlananSatirlar.Add($"Satır {satirNo}: {string.Join("; ", hatalar)}");
                        continue;
                    }

                    string Hucre(string ad) => sutunlar[sutunHaritasi[ad]];

                    // Id'yi veritabanı verir. Şifre sütunu varsa da okunmaz (YokSayilanSutunlar).
                    var kayit = new VeriSetiKaydi
                    {
                        Eposta = Hucre("eposta"),
                        TcKimlikNo = Hucre("tckimlikno"),
                        OgrenciNo = Hucre("ogrencino"),
                        Ad = Hucre("ad"),
                        Soyad = Hucre("soyad"),
                        Uyruk = Hucre("uyruk"),
                        Bolum = Hucre("bolum"),
                        DogumTarihi = dogumTarihi,
                        Adres = Hucre("ikametgahadresi"),
                        Telefon = Hucre("telefon"),
                        Ek16TeslimYili = Hucre("ek16teslimyili"),
                        TamamlananStajGunu = tamamlananStajGunu,
                        SaglikYardimStatusu = saglikYardimStatusu
                    };

                    this.KayitListesi.Add(kayit);
                    gorulenOgrenciNolar.Add(kayit.OgrenciNo);
                    gorulenEpostalar.Add(kayit.Eposta);
                }
                catch (Exception ex)
                {
                    AtlananSatirlar.Add($"Satır {satirNo}: beklenmeyen hata ({ex.Message})");
                }
            }

            Console.WriteLine($"Toplam {this.KayitListesi.Count} öğrenci okundu, {this.AtlananSatirlar.Count} satır atlandı.");
            return true;
        }

        // Bir satırı kurallara göre denetler; bulunan tüm hataları liste olarak döner.
        // Liste boşsa satır geçerlidir ve out parametreleri dönüştürülmüş değerleri taşır.
        private static List<string> SatiriDenetle(
            string[] sutunlar,
            int baslikSutunSayisi,
            Dictionary<string, int> harita,
            HashSet<string> gorulenOgrenciNolar,
            HashSet<string> gorulenEpostalar,
            out DateTime dogumTarihi,
            out int tamamlananStajGunu,
            out int saglikYardimStatusu)
        {
            var hatalar = new List<string>();
            dogumTarihi = default;
            tamamlananStajGunu = 0;
            saglikYardimStatusu = 0;

            // 1) Sütun sayısı: eksik/fazla sütunda değerler kayar, diğer kontroller anlamsız olur.
            if (sutunlar.Length != baslikSutunSayisi)
            {
                hatalar.Add($"sütun sayısı {sutunlar.Length}, başlıkta {baslikSutunSayisi} olmalı");
                return hatalar;
            }

            string Hucre(string ad) => sutunlar[harita[ad]];

            // 2) Boş olamaz alanlar
            foreach (var ad in BosOlamazSutunlar)
            {
                if (string.IsNullOrWhiteSpace(Hucre(ad)))
                    hatalar.Add($"{ad} boş olamaz");
            }

            // 3) Uyruk ve buna göre TC / yabancı kimlik no kuralları
            string tc = Hucre("tckimlikno");
            if (!UyrukCevirici.TryCevir(Hucre("uyruk"), out UyrukTuru uyruk))
            {
                hatalar.Add($"uyruk tanınmıyor (\"{Hucre("uyruk")}\")");
            }
            else if (!string.IsNullOrWhiteSpace(tc))
            {
                bool sadeceRakam = tc.All(char.IsAsciiDigit);

                if (tc.Length != 11)
                    hatalar.Add($"TC kimlik no 11 haneli değil ({tc.Length} hane)");
                else if (!sadeceRakam)
                    hatalar.Add("TC kimlik no sadece rakamlardan oluşmalı");
                else if (uyruk == UyrukTuru.TC && tc[0] == '0')
                    hatalar.Add("TC kimlik no 0 ile başlayamaz");
                else if (uyruk == UyrukTuru.Yabanci && !tc.StartsWith("99"))
                    hatalar.Add("yabancı kimlik no 99 ile başlamalı");
            }

            // 4) Doğum tarihi
            if (!DateTime.TryParseExact(Hucre("dogumtarihi"), TarihFormatlari, CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out dogumTarihi))
                hatalar.Add($"doğum tarihi geçersiz (\"{Hucre("dogumtarihi")}\")");

            // 5) Tamamlanan staj günü sayı olmalı
            if (!int.TryParse(Hucre("tamamlananstajgunu"), out tamamlananStajGunu))
                hatalar.Add($"tamamlanan staj günü sayı değil (\"{Hucre("tamamlananstajgunu")}\")");

            // 6) Sağlık yardım statüsü resmi Ek-16'daki seçeneklerden biri (1-6) olmalı
            if (!int.TryParse(Hucre("saglikyardimistatusu"), out saglikYardimStatusu)
                || saglikYardimStatusu < 1 || saglikYardimStatusu > 6)
                hatalar.Add($"sağlık yardımı statüsü 1-6 arasında bir sayı değil (\"{Hucre("saglikyardimistatusu")}\")");

            // 7) Aynı dosyada daha önce geçen öğrenci no / e-posta
            if (!string.IsNullOrWhiteSpace(Hucre("ogrencino")) && gorulenOgrenciNolar.Contains(Hucre("ogrencino")))
                hatalar.Add($"öğrenci no {Hucre("ogrencino")} dosyada tekrar ediyor");
            if (!string.IsNullOrWhiteSpace(Hucre("eposta")) && gorulenEpostalar.Contains(Hucre("eposta")))
                hatalar.Add($"e-posta {Hucre("eposta")} dosyada tekrar ediyor");

            return hatalar;
        }
    }
}
