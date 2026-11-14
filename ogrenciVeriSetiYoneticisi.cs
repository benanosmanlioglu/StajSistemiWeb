using System;
using System.Collections.Generic;
using System.IO;


    // Sisteme toplu olarak yüklenen öğrenci veri seti dosyasını (CSV formatında)
    // okuyarak bellekte Ogrenci nesnelerine dönüştüren ve yöneten servis sınıfıdır.
    
    
namespace StajSistemi.Modeller
{
    
    public class OgrenciVeriSetiYoneticisi
    {
        public List<Ogrenci> OgrenciListesi { get; private set; }

        public OgrenciVeriSetiYoneticisi()
        {
            this.OgrenciListesi = new List<Ogrenci>();
        }
        private static string BasligiTemizle(string baslik)
        {
            if (string.IsNullOrWhiteSpace(baslik)) return string.Empty;

              return baslik.Trim()
                           .Trim('\uFEFF', '\u200B')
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
                Console.WriteLine($"Hata: Belirtilen dosya bulunamadı -> {dosyaYolu}");
                return false;
            }

            try
            {
                string[] satirlar = File.ReadAllLines(dosyaYolu);
                
                
                if (satirlar.Length < 2)
                {
                    Console.WriteLine("Hata: CSV dosyası boş veya sadece başlıktan oluşuyor.");
                    return false;
                }
                string[] basliklar = satirlar[0].Split(';');
                Dictionary<string, int> sutunHaritasi = new Dictionary<string, int>();
                

                for (int i = 0; i < basliklar.Length; i++)
                {
                    string temizBaslik = BasligiTemizle(basliklar[i]);
                    if (!string.IsNullOrEmpty(temizBaslik) && !sutunHaritasi.ContainsKey(temizBaslik))
                    {
                        sutunHaritasi[temizBaslik] = i;
                    }
                }

                    
                for (int i = 1; i < satirlar.Length; i++)
                {
                    string satir = satirlar[i].Trim();
                    if (string.IsNullOrWhiteSpace(satir)) continue;

                    string[] sutunlar = satir.Split(';');

                    int id = int.Parse(sutunlar[sutunHaritasi["id"]]);
                    string eposta = sutunlar[sutunHaritasi["eposta"]];
                    string parolaOzeti = sutunlar[sutunHaritasi["parolaozeti"]];
                    string tcKimlikNo = sutunlar[sutunHaritasi["tckimlikno"]];
                    string ogrenciNo = sutunlar[sutunHaritasi["ogrencino"]];
                    string ad = sutunlar[sutunHaritasi["ad"]];
                    string soyad = sutunlar[sutunHaritasi["soyad"]];
                    DateTime dogumTarihi = DateTime.Parse(sutunlar[sutunHaritasi["dogumtarihi"]]);
                    string uyruk = sutunlar[sutunHaritasi["uyruk"]];
                    string bolum = sutunlar[sutunHaritasi["bolum"]];
                    string adres = sutunlar[sutunHaritasi["ikametgahadresi"]]; 
                    string ek16TeslimYili = sutunlar[sutunHaritasi["ek16teslimyili"]];
                    string telefon = sutunlar[sutunHaritasi["telefon"]];
                    int tamamlananStajGunu = int.Parse(sutunlar[sutunHaritasi["tamamlananstajgunu"]]);
                    bool saglikSigortasiVarMi = bool.Parse(sutunlar[sutunHaritasi["saglikyardimistatusu"]]);
                    
                    Ogrenci yeniOgrenci = new Ogrenci(
                            id,
                            eposta,
                            parolaOzeti,
                            tcKimlikNo,
                            ogrenciNo,
                            ad,
                            soyad,
                            uyruk,
                            bolum,
                            dogumTarihi,
                            adres,
                            telefon,
                            ek16TeslimYili,
                            tamamlananStajGunu,
                            saglikSigortasiVarMi);

                            this.OgrenciListesi.Add(yeniOgrenci);

                }

                               

                Console.WriteLine($"Başarılı: Toplam {this.OgrenciListesi.Count} öğrenci sisteme aktarıldı.");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Veri seti okunurken bir hata oluştu: {ex.Message}");
                return false;
            }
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
