using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;


    // Sisteme toplu olarak yüklenen öğrenci veri seti dosyasını (CSV formatında)
    // okuyarak bellekte Ogrenci nesnelerine dönüştüren ve yöneten servis sınıfıdır.


namespace StajSistemi.Modeller
{

    public class OgrenciVeriSetiYoneticisi
    {
        public List<Ogrenci> OgrenciListesi { get; private set; }

        // Yüklenemeyen her satır sebebiyle birlikte buraya eklenir.
        // Örnek: "Satır 7: TC kimlik no 11 haneli değil"
        public List<string> AtlananSatirlar { get; private set; }

        // Dosyanın tamamı okunamadığında (dosya yok, boş, zorunlu sütun eksik) sebebi
        public string? DosyaHatasi { get; private set; }

        // CSV'de mutlaka bulunması gereken sütunlar (BasligiTemizle'den geçmiş halleri)
        private static readonly string[] ZorunluSutunlar =
        {
            "id", "eposta", "parolaozeti", "tckimlikno", "ogrencino", "ad", "soyad",
            "dogumtarihi", "uyruk", "bolum", "ikametgahadresi", "ek16teslimyili",
            "telefon", "tamamlananstajgunu", "saglikyardimistatusu"
        };

        // Boş bırakılamayacak sütunlar
        private static readonly string[] BosOlamazSutunlar =
        {
            "id", "eposta", "ogrencino", "tckimlikno", "ad", "soyad"
        };

        // Kabul edilen doğum tarihi biçimleri
        private static readonly string[] TarihFormatlari = { "yyyy-MM-dd", "dd.MM.yyyy", "d.M.yyyy" };

        public OgrenciVeriSetiYoneticisi()
        {
            this.OgrenciListesi = new List<Ogrenci>();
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
                                                         out _, out DateTime dogumTarihi,
                                                         out int tamamlananStajGunu, out int saglikYardimStatusu);

                    if (hatalar.Count > 0)
                    {
                        AtlananSatirlar.Add($"Satır {satirNo}: {string.Join("; ", hatalar)}");
                        continue;
                    }

                    string Hucre(string ad) => sutunlar[sutunHaritasi[ad]];

                    // Id 0 verilir: veritabanı kendi Id'sini atar, CSV'deki id ile çakışma olmaz.
                    // (CSV'deki id yine de SatiriDenetle'de sayı mı diye kontrol edilir.)
                    // Parola düz metin saklanmaz; özeti (hash) alınıp öyle kaydedilir.
                    Ogrenci yeniOgrenci = new Ogrenci(
                            0,
                            Hucre("eposta"),
                            Kullanici.ParolayiOzetle(Hucre("parolaozeti")),
                            Hucre("tckimlikno"),
                            Hucre("ogrencino"),
                            Hucre("ad"),
                            Hucre("soyad"),
                            Hucre("uyruk"),
                            Hucre("bolum"),
                            dogumTarihi,
                            Hucre("ikametgahadresi"),
                            Hucre("telefon"),
                            Hucre("ek16teslimyili"),
                            tamamlananStajGunu,
                            saglikYardimStatusu);

                    this.OgrenciListesi.Add(yeniOgrenci);
                    gorulenOgrenciNolar.Add(yeniOgrenci.OgrenciNo);
                    gorulenEpostalar.Add(yeniOgrenci.Eposta);
                }
                catch (Exception ex)
                {
                    AtlananSatirlar.Add($"Satır {satirNo}: beklenmeyen hata ({ex.Message})");
                }
            }

            Console.WriteLine($"Toplam {this.OgrenciListesi.Count} öğrenci okundu, {this.AtlananSatirlar.Count} satır atlandı.");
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
            out int id,
            out DateTime dogumTarihi,
            out int tamamlananStajGunu,
            out int saglikYardimStatusu)
        {
            var hatalar = new List<string>();
            id = 0;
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

            // 3) id sayı olmalı
            if (!string.IsNullOrWhiteSpace(Hucre("id")) && !int.TryParse(Hucre("id"), out id))
                hatalar.Add($"id sayı değil (\"{Hucre("id")}\")");

            // 4) Uyruk ve buna göre TC / yabancı kimlik no kuralları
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

            // 5) Doğum tarihi
            if (!DateTime.TryParseExact(Hucre("dogumtarihi"), TarihFormatlari, CultureInfo.InvariantCulture,
                                        DateTimeStyles.None, out dogumTarihi))
                hatalar.Add($"doğum tarihi geçersiz (\"{Hucre("dogumtarihi")}\")");

            // 6) Tamamlanan staj günü sayı olmalı
            if (!int.TryParse(Hucre("tamamlananstajgunu"), out tamamlananStajGunu))
                hatalar.Add($"tamamlanan staj günü sayı değil (\"{Hucre("tamamlananstajgunu")}\")");

            // 7) Sağlık yardım statüsü resmi Ek-16'daki seçeneklerden biri (1-6) olmalı
            if (!int.TryParse(Hucre("saglikyardimistatusu"), out saglikYardimStatusu)
                || saglikYardimStatusu < 1 || saglikYardimStatusu > 6)
                hatalar.Add($"sağlık yardımı statüsü 1-6 arasında bir sayı değil (\"{Hucre("saglikyardimistatusu")}\")");

            // 8) Aynı dosyada daha önce geçen öğrenci no / e-posta
            if (!string.IsNullOrWhiteSpace(Hucre("ogrencino")) && gorulenOgrenciNolar.Contains(Hucre("ogrencino")))
                hatalar.Add($"öğrenci no {Hucre("ogrencino")} dosyada tekrar ediyor");
            if (!string.IsNullOrWhiteSpace(Hucre("eposta")) && gorulenEpostalar.Contains(Hucre("eposta")))
                hatalar.Add($"e-posta {Hucre("eposta")} dosyada tekrar ediyor");

            return hatalar;
        }


        public bool Ek16VeOgrenciBilgileriniKarsilastir(Ogrenci sistemdekiOgrenci, string formTc, string formOgrenciNo, Ek16Belgesi belge)
        {
            bool uyusuyorMu = true;

            if (sistemdekiOgrenci.TcKimlikNo != formTc)
            {
                belge.HataEkle("Ek-16 formundaki T.C. Kimlik No ile sistemdeki kayıt uyuşmuyor!");
                uyusuyorMu = false;
            }

            if (sistemdekiOgrenci.OgrenciNo != formOgrenciNo)
            {
                belge.HataEkle("Ek-16 formundaki Öğrenci No ile sistemdeki kayıt uyuşmuyor!");
                uyusuyorMu = false;
            }

            return uyusuyorMu;
        }

        public Ogrenci OgrenciBulTc(string tcKimlikNo)
        {
            return this.OgrenciListesi.Find(o => o.TcKimlikNo == tcKimlikNo);
        }


        public Ogrenci OgrenciBulNumara(string ogrenciNo)
        {
            return this.OgrenciListesi.Find(o => o.OgrenciNo == ogrenciNo);
        }
    }
}
