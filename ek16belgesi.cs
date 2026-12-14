using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace StajSistemi.Modeller
{
    // Resmi Ek-16 (Staj Kabul Formu) üzerindeki bütün alanları taşıyan model.
    // Alanlar görüntü işleme servisinin (GorselIslemeApi) okuduğu değerlerle doldurulur.
    public class Ek16Belgesi
    {

        public int Id { get; set; }
        public int OgrenciId { get; set; }
        public string DosyaAdi { get; set; } = string.Empty;
        public string DosyaYolu { get; set; } = string.Empty;
        public string DosyaFormati { get; set; } = string.Empty;
        public string GoogleFormUrl { get; set; } = string.Empty;

        // ---- Google Form otomatik gönderimi (4.6) ----
        // Belge Tamamlandı olunca form bir kez gönderilir; sonuç burada saklanır, öğrenci ve admin sayfalarında görünür.
        public GoogleFormDurumu GoogleFormDurumu { get; set; } = GoogleFormDurumu.Gonderilmedi;
        public DateTime? GoogleFormGonderimZamani { get; set; }
        public string GoogleFormSonucMesaji { get; set; } = string.Empty;
        public List<string> GoogleFormGonderilenler { get; set; } = new();
        public List<string> GoogleFormEslesmeyenSorular { get; set; } = new();

        // Tamamlanmış, form adresi girilmiş ve daha önce başarıyla gönderilmemiş belge gönderilebilir
        [NotMapped]
        public bool GoogleFormGonderilebilirMi =>
            Durum == BelgeStatusu.Tamamlandi && !string.IsNullOrWhiteSpace(GoogleFormUrl)
            && GoogleFormDurumu != GoogleFormDurumu.Gonderildi;
        public DateTime YuklemeTarihi { get; set; } = DateTime.Now;

        // Görüntü işleme servisinin belgeyi nasıl okuduğu: "docx", "pdf", "ocr", "pdf-tarama→ocr" ...
        public string OkumaKaynagi { get; set; } = string.Empty;

        // Belge görüntüden (fotoğraf, tarama) OCR ile okunduysa true; OCR harf karıştırabilir
        [NotMapped]
        public bool GoruntudenOkunduMu => OkumaKaynagi.Contains("ocr", StringComparison.OrdinalIgnoreCase);

        // Admin elle inceleyip "Hatalı / Eksik" yaptığında yazdığı not (öğrenci panelinde görünür)
        public string AdminNotu { get; set; } = string.Empty;

        // Admin'in belge alanlarında yaptığı düzeltmeler, ör. "14.12.2026 15:30 · Telefon: "..." → "..."".
        // Admin ve öğrenci sayfalarında görünür; öğrenci yeni belge yükleyince silinir.
        public List<string> AdminDuzeltmeleri { get; set; } = new();

        // ---- ÖĞRENCİNİN bölümü ----
        public string TcKimlikNo { get; set; } = string.Empty;
        public string Uyruk { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public DateTime? DogumTarihi { get; set; }
        public string OgrenciNo { get; set; } = string.Empty;
        public int? OncekiStajGunu { get; set; }

        // Stajın yapılacağı öğretim yılı, örn. "2026-2027 Bahar" (6.3 öğretim yılı tutarlılığı)
        public string OgretimYili { get; set; } = string.Empty;

        // Öğrencinin belgede yazan iletişim bilgileri (6.1 alan format kontrolleri)
        public string OgrenciAdresi { get; set; } = string.Empty;
        public string OgrenciTelefonu { get; set; } = string.Empty;
        public string OgrenciEposta { get; set; } = string.Empty;

        // Sağlık yardım statüsü 1-6. Hiçbir kutu işaretli değilse null, birden fazla işaretliyse 0.
        public int? SaglikYardimStatusu { get; set; }

        // ---- STAJ YAPILAN YERİN bölümü ----
        public string FirmaAdi { get; set; } = string.Empty;
        public string FirmaHizmetAlani { get; set; } = string.Empty;
        public string FirmaTelefonu { get; set; } = string.Empty;
        public string FirmaFaksNo { get; set; } = string.Empty;
        public string FirmaEposta { get; set; } = string.Empty;
        public string FirmaWebAdresi { get; set; } = string.Empty;
        public string FirmaAdresi { get; set; } = string.Empty;

        // E/H alanları: null = belgede boş ya da okunamadı
        public bool? YurtdisiStajiMi { get; set; }
        public bool? HaftaSonuCalisiliyorMu { get; set; }
        public bool? UcretAliyorMu { get; set; }

        public int? CalisanSayisi { get; set; }
        public int? IsyerindekiMuhendisSayisi { get; set; }

        // Mühendis sayısı 5'in altındaysa öğrenci, mühendisin mezun olduğu bölümü panelden girer (6.5)
        public string MuhendisBolumu { get; set; } = string.Empty;

        // Belgede yazan staj tarihleri ve gün sayısı (okunamazsa varsayılan değerde kalır)
        public DateTime BaslangicTarihi { get; set; }
        public DateTime BitisTarihi { get; set; }
        public int ToplamIsGunu { get; set; }

        // Öğrencinin panelde seçtiği tarih aralığı ve haftalık çalışma günleri (6.3).
        // Sistem iş gününü bunlarla hesaplar, sonra belgedeki tarih ve gün sayısıyla karşılaştırır.
        public DateTime SecilenBaslangicTarihi { get; set; }
        public DateTime SecilenBitisTarihi { get; set; }
        public List<DayOfWeek> SecilenHaftalikGunler { get; set; } = new();

        // Öğrencinin yükleme formunda girdiği staj bilgileri (öğrenci beyanı). Belgeden okunanlarla karşılaştırılır
        // (OgrenciBeyaniKarsilastirmaDogrulayici). Boş/null ise o alan karşılaştırılmaz (ör. bu alanlardan önce yüklenen belge).
        public string BeyanFirmaAdi { get; set; } = string.Empty;
        public string BeyanOgretimYili { get; set; } = string.Empty;
        public bool? BeyanYurtdisiStajiMi { get; set; }
        public bool? BeyanUcretAliyorMu { get; set; }
        public int? BeyanMuhendisSayisi { get; set; }

        // ---- İŞVEREN VEYA YETKİLİNİN bölümü ----
        public string IsverenAdSoyad { get; set; } = string.Empty;
        public string IsverenUnvani { get; set; } = string.Empty;
        public string IsverenEposta { get; set; } = string.Empty;
        public string IsverenTelefonu { get; set; } = string.Empty;

        // ---- Onay kısımları ----
        // Kaşe/imza dolu olmalı; öğrenci ve danışman onay kısımları teslim aşamasında boş olmalı
        public bool KaseVeImzaVarMi { get; set; } = true;
        public bool OgrenciOnayVarMi { get; set; } = false;
        public bool DanismanOnayVarMi { get; set; } = false;

        // Görüntü işleme servisinin belgede boş bulduğu ve okuyamadığı alanlar (raporda gösterilir)
        public List<string> BosAlanlar { get; set; } = new();
        public List<string> OkunamayanAlanlar { get; set; } = new();

        // Belgeden okunamayan alanların anahtarları (ör. "DogumTarihi", "KaseImza"). Veri tabanına yazılmaz;
        // yükleme sırasında doldurulur. Kurallar bu alanları hata saymaz, "elle kontrol gerekli" olarak bildirir.
        [NotMapped]
        public HashSet<string> OkunamayanAnahtarlar { get; set; } = new();

        public bool OkunamadiMi(string anahtar) => OkunamayanAnahtarlar.Contains(anahtar);

        // OCR'ın okuyup biçime uymadığı için kabul etmediği "TC / uyruk" metni (ör. 10 hane). 4.3'te
        // veri tabanındaki TC ile karşılaştırılır; en fazla 1 karakter farklıysa kayıttaki TC kabul edilir.
        [NotMapped]
        public string OcrHamTc { get; set; } = string.Empty;

        // OCR'ın kısmen okuduğu TC veri tabanıyla eşleştiyse rapora yazılacak bilgi notu (elle kontrol istemez)
        [NotMapped]
        public string TcEslesmeNotu { get; set; } = string.Empty;

        // OCR yolunda komşu hücreye taşmış e-posta / telefon kendi alanına alındıysa rapora yazılacak bilgi notu
        [NotMapped]
        public string KomsuHucreNotu { get; set; } = string.Empty;


        public BelgeStatusu Durum { get; set; } = BelgeStatusu.Yuklendi;
        public bool KilitliMi { get; set; } = false;
        public List<string> HataKayitlari { get; set; } = new();


        public Ek16Belgesi()
        {
            YuklemeTarihi = DateTime.Now;
            SecilenHaftalikGunler = new List<DayOfWeek>
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
            };
        }


        public Ek16Belgesi(
            int id,
            int ogrenciId,
            string tcKimlikNo,
            string dosyaAdi,
            string dosyaYolu,
            string dosyaFormati,
            string googleFormUrl,
            DateTime baslangicTarihi,
            DateTime bitisTarihi,
            int toplamIsGunu,
            string firmaAdi,
            List<DayOfWeek>? secilenHaftalikGunler = null
        ) : this()
        {
            Id = id;
            OgrenciId = ogrenciId;
            TcKimlikNo = tcKimlikNo;
            DosyaAdi = dosyaAdi;
            DosyaYolu = dosyaYolu;
            DosyaFormati = dosyaFormati;
            GoogleFormUrl = googleFormUrl;
            BaslangicTarihi = baslangicTarihi;
            BitisTarihi = bitisTarihi;
            ToplamIsGunu = toplamIsGunu;
            FirmaAdi = firmaAdi;

            if (secilenHaftalikGunler != null && secilenHaftalikGunler.Count > 0)
            {
                SecilenHaftalikGunler = secilenHaftalikGunler;
            }
        }

        public void HataEkle(string hataMesaji)
        {
            if (!string.IsNullOrWhiteSpace(hataMesaji))
            {
                HataKayitlari.Add(hataMesaji);
                Durum = BelgeStatusu.HataliVeyaEksik;
            }
        }

        public void HatalariTemizle()
        {
            HataKayitlari.Clear();
            Durum = BelgeStatusu.Inceleniyor;
        }

        public void KaseImzaDurumunuGuncelle(bool varMi)
        {
            KaseVeImzaVarMi = varMi;
        }

        public void DurumuGuncelle(BelgeStatusu yeniDurum)
        {
            if (KilitliMi) return;
            Durum = yeniDurum;
        }

        // Okunamayan alan varsa belge otomatik tamamlanmaz: elle kontrol gerektiği için "İnceleniyor" kalır
        public void BelgeyiOnayla()
        {
            if (HataKayitlari.Count == 0 && KaseVeImzaVarMi && OkunamayanAlanlar.Count == 0)
            {
                Durum = BelgeStatusu.Onaylandi;
                BelgeyiTamamla();
            }
        }

        public void BelgeyiTamamla()
        {
            if (Durum == BelgeStatusu.Onaylandi)
            {
                Durum = BelgeStatusu.Tamamlandi;
                KilitliMi = true;
            }
        }

        public bool OgrenciDuzenleyebilirMi()
        {
            return Durum != BelgeStatusu.Tamamlandi && !KilitliMi;
        }

        // ---- Admin'in elle incelemesi: İnceleniyor → Onaylandı → Tamamlandı, ya da not ile Hatalı / Eksik ----

        public bool AdminOnaylayabilirMi => Durum == BelgeStatusu.Inceleniyor && !KilitliMi;
        public bool AdminTamamlayabilirMi => Durum == BelgeStatusu.Onaylandi && !KilitliMi;
        public bool AdminHataliIsaretleyebilirMi =>
            (Durum == BelgeStatusu.Inceleniyor || Durum == BelgeStatusu.Onaylandi) && !KilitliMi;

        public bool AdminOnayla()
        {
            if (!AdminOnaylayabilirMi) return false;
            Durum = BelgeStatusu.Onaylandi;
            AdminNotu = string.Empty;
            return true;
        }

        public bool AdminTamamla()
        {
            if (!AdminTamamlayabilirMi) return false;
            BelgeyiTamamla(); // Tamamlandı + kilitli
            return true;
        }

        // Admin'in notu hem belgenin hata kayıtlarına hem de öğrencinin göreceği AdminNotu alanına yazılır
        public bool AdminHataliIsaretle(string not)
        {
            if (!AdminHataliIsaretleyebilirMi || string.IsNullOrWhiteSpace(not)) return false;
            AdminNotu = not.Trim();
            HataEkle($"[Admin incelemesi] {AdminNotu}");
            return true;
        }

        // Yeni dosya yüklenince önceki gönderimin sonucu silinir; form adresi kalır
        public void GoogleFormSonucunuSifirla()
        {
            GoogleFormDurumu = GoogleFormDurumu.Gonderilmedi;
            GoogleFormGonderimZamani = null;
            GoogleFormSonucMesaji = string.Empty;
            GoogleFormGonderilenler = new();
            GoogleFormEslesmeyenSorular = new();
        }

        // Admin kilidi açınca belge tekrar "İnceleniyor" olur; böylece
        // OgrenciDuzenleyebilirMi() true döner ve öğrenci yeniden yükleyebilir.
        public void AdminGuncellemeIzniVer()
        {
            KilitliMi = false;
            Durum = BelgeStatusu.Inceleniyor;
        }
    }
}
