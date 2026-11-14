using System;
using System.Collections.Generic;

namespace StajSistemi.Modeller
{
    public class Ek16Belgesi
    {
        // 1. Temel Tanımlayıcılar ve Dosya Bilgileri
        public int Id { get; set; }
        public int OgrenciId { get; set; }
        public string TcKimlikNo { get; set; } = string.Empty;
        public string DosyaAdi { get; set; } = string.Empty;
        public string DosyaYolu { get; set; } = string.Empty;
        public string DosyaFormati { get; set; } = string.Empty;
        public string GoogleFormUrl { get; set; } = string.Empty;

        // 2. Staj Takvim Bilgileri
        public DateTime BaslangicTarihi { get; set; }
        public DateTime BitisTarihi { get; set; }
        public int ToplamIsGunu { get; set; }
        public DateTime YuklemeTarihi { get; set; } = DateTime.Now;
        public List<DayOfWeek> SecilenHaftalikGunler { get; set; } = new();

        // 3. Firma ve Yetkili Mühendis Bilgileri
        public string FirmaAdi { get; set; } = string.Empty;
        public string MuhendisAdi { get; set; } = string.Empty;
        public string MuhendisUnvani { get; set; } = string.Empty;
        public string MuhendisOdaSicilNo { get; set; } = string.Empty;
        public int IsyerindekiMuhendisSayisi { get; set; } = 1;
        public string MuhendisBolumu { get; set; } = string.Empty;

        // 4. Onay ve Kaşe Alanları (PDF 6.4)
        public bool KaseVeImzaVarMi { get; set; } = true;
        public bool OgrenciOnayVarMi { get; set; } = false;
        public bool DanismanOnayVarMi { get; set; } = false;

        // 5. Durum ve Denetim Bilgileri
        public BelgeStatusu Durum { get; set; } = BelgeStatusu.Yuklendi;
        public bool KilitliMi { get; set; } = false;
        public List<string> HataKayitlari { get; set; } = new();

        // Parametresiz kurucu (Form binding ve nesne başlatma kolaylığı için)
        public Ek16Belgesi()
        {
            YuklemeTarihi = DateTime.Now;
            SecilenHaftalikGunler = new List<DayOfWeek>
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
            };
        }

        // Dolu kurucu metot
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
            string muhendisAdi,
            string muhendisUnvani,
            string muhendisOdaSicilNo,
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
            MuhendisAdi = muhendisAdi;
            MuhendisUnvani = muhendisUnvani;
            MuhendisOdaSicilNo = muhendisOdaSicilNo;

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

        public void BelgeyiOnayla()
        {
            if (HataKayitlari.Count == 0 && KaseVeImzaVarMi)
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

        public void AdminGuncellemeIzniVer()
        {
            KilitliMi = false;
        }
    }
}