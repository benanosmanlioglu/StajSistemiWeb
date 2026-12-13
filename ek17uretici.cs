using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ClosedXML.Excel;

// Resmi Ek-17 "Staj Başvuru Listesi" şablonunu (Ornekler/ek17_resmi_bos.xlsx) ClosedXML ile doldurur.
// Listeye yalnızca "Tamamlandı" statüsündeki belgeler girebilir. Şablonda 17 öğrenci satırı vardır;
// fazlası için satır eklenir. Farklı bölümlerden öğrenci seçilirse her bölüm ayrı bir sayfaya yazılır
// (başlıkta tek bir bölüm adı olduğu için).
namespace StajSistemi.Modeller
{
    // Listedeki bir satır: Tamamlandı belge + öğrencinin kütük kaydı
    public record Ek17Satiri(Ek16Belgesi Belge, Ogrenci Ogrenci);

    public class Ek17Uretici
    {
        public const int SablonSatirSayisi = 17;

        // Şablondaki yerler (1'den başlayan satır numaraları)
        private const string SablonSayfaAdi = "Ek17 Formu";
        private const int IlkVeriSatiri = 6;
        private const double VeriSatiriYuksekligi = 12.6;
        private const int SatirBasinaKarakter = 30; // İşletme Adı-Adresi sütununun bir satırına sığan yaklaşık harf

        private static readonly CultureInfo TurkceKultur = new("tr-TR");
        private static readonly Regex DonemDeseni = new(@"^(\d{4})-(\d{4})$");

        private readonly string _sablonYolu;

        public Ek17Uretici(string sablonYolu)
        {
            _sablonYolu = sablonYolu;
        }

        // "2026-2027" gibi ardışık iki yıl olmalı
        public static bool DonemGecerliMi(string? donem)
        {
            var e = DonemDeseni.Match(donem?.Trim() ?? string.Empty);
            return e.Success && int.Parse(e.Groups[2].Value) == int.Parse(e.Groups[1].Value) + 1;
        }

        // Doldurulmuş .xlsx dosyasının baytlarını döndürür
        public byte[] ListeUret(IReadOnlyList<Ek17Satiri> satirlar, string donem,
                                string duzenleyenAdSoyad, string duzenleyenTelefon, DateTime tarih)
        {
            if (satirlar.Count == 0)
                throw new ArgumentException("Listeye en az bir öğrenci seçilmelidir.");
            if (!DonemGecerliMi(donem))
                throw new ArgumentException("Dönem \"2026-2027\" biçiminde, ardışık iki yıl olmalıdır.");

            var tamamlanmamis = satirlar.Where(s => s.Belge.Durum != BelgeStatusu.Tamamlandi).ToList();
            if (tamamlanmamis.Count > 0)
                throw new InvalidOperationException("Ek-17 listesine yalnızca 'Tamamlandı' belgeler girebilir: "
                    + string.Join(", ", tamamlanmamis.Select(s => $"{s.Ogrenci.Ad} {s.Ogrenci.Soyad}")) + ".");

            using var kitap = new XLWorkbook(_sablonYolu);
            var sablon = kitap.Worksheet(SablonSayfaAdi);

            var bolumler = satirlar
                .GroupBy(s => s.Ogrenci.Bolum?.Trim() ?? string.Empty)
                .OrderBy(g => g.Key, StringComparer.Create(TurkceKultur, true))
                .ToList();

            // Önce boş şablonun kopyaları alınır (doldurulmuş sayfa kopyalanmasın), sonra her biri doldurulur
            var sayfalar = new List<IXLWorksheet> { sablon };
            for (int i = 1; i < bolumler.Count; i++)
                sayfalar.Add(sablon.CopyTo(SayfaAdi(bolumler[i].Key, i), sablon.Position + i));
            if (bolumler.Count > 1) sablon.Name = SayfaAdi(bolumler[0].Key, 0);

            for (int i = 0; i < bolumler.Count; i++)
            {
                var sirali = bolumler[i]
                    .OrderBy(s => s.Ogrenci.Soyad, StringComparer.Create(TurkceKultur, true))
                    .ThenBy(s => s.Ogrenci.Ad, StringComparer.Create(TurkceKultur, true))
                    .ToList();
                SayfayiDoldur(sayfalar[i], bolumler[i].Key, donem.Trim(), sirali, duzenleyenAdSoyad, duzenleyenTelefon, tarih);
            }

            using var akis = new MemoryStream();
            kitap.SaveAs(akis);
            return akis.ToArray();
        }

        private static void SayfayiDoldur(IXLWorksheet sayfa, string bolum, string donem, List<Ek17Satiri> satirlar,
                                          string duzenleyenAdSoyad, string duzenleyenTelefon, DateTime tarih)
        {
            // Başlık: bölüm adı ve dönem ("……" yerleri)
            if (bolum.Length > 0)
                sayfa.Cell("B2").Value = $"KOCAELİ ÜNİVERSİTESİ {bolum.ToUpper(TurkceKultur)} BÖLÜMÜ";
            sayfa.Cell("B3").Value = $"{donem}   EĞİTİM ÖĞRETİM DÖNEMİ STAJ BAŞVURU LİSTESİ";

            // 17'den fazla öğrenci: son veri satırının altına satır eklenir (biçimi son satırdan alınır)
            int sonSablonSatiri = IlkVeriSatiri + SablonSatirSayisi - 1;
            if (satirlar.Count > SablonSatirSayisi)
                sayfa.Row(sonSablonSatiri).InsertRowsBelow(satirlar.Count - SablonSatirSayisi);

            int veriSatiriSayisi = Math.Max(satirlar.Count, SablonSatirSayisi);
            for (int i = 0; i < veriSatiriSayisi; i++)
            {
                int r = IlkVeriSatiri + i;
                sayfa.Cell(r, "B").Value = i + 1;
                if (i < satirlar.Count) SatiriYaz(sayfa, r, satirlar[i]);
            }

            // Alttaki Tarih ve Düzenleyen alanları: etiketler C sütununda, değerler yanındaki D hücresine
            // (satır eklendiyse yerleri kaydığı için öğrenci satırlarının altında etiket metniyle bulunur)
            int sonVeriSatiri = IlkVeriSatiri + veriSatiriSayisi - 1;
            EtiketinYaninaYaz(sayfa, sonVeriSatiri, "Tarih", tarih.Date, "dd.MM.yyyy");
            EtiketinYaninaYaz(sayfa, sonVeriSatiri, "Adı-Soyadı", duzenleyenAdSoyad.Trim());
            EtiketinYaninaYaz(sayfa, sonVeriSatiri, "Telefon", duzenleyenTelefon.Trim());
        }

        private static void SatiriYaz(IXLWorksheet sayfa, int r, Ek17Satiri satir)
        {
            var ogrenci = satir.Ogrenci;
            var belge = satir.Belge;

            sayfa.Cell(r, "C").Value = ogrenci.Ad;
            sayfa.Cell(r, "D").Value = ogrenci.Soyad;

            // 99 ile başlayan numara yabancı uyruktur, uyruk da yazılır (şablon dipnotu)
            var tc = sayfa.Cell(r, "E");
            tc.Value = ogrenci.TcKimlikNo.StartsWith("99") && ogrenci.Uyruk.Length > 0
                ? $"{ogrenci.TcKimlikNo}\n{ogrenci.Uyruk}"
                : ogrenci.TcKimlikNo;
            tc.Style.Alignment.WrapText = true;

            TarihYaz(sayfa.Cell(r, "F"), ogrenci.DogumTarihi);
            if (ogrenci.SaglikYardimStatusu is >= 1 and <= 6)
                sayfa.Cell(r, "G").Value = ogrenci.SaglikYardimStatusu;
            TarihYaz(sayfa.Cell(r, "H"), belge.BaslangicTarihi);
            TarihYaz(sayfa.Cell(r, "I"), belge.BitisTarihi);
            if (belge.ToplamIsGunu > 0)
                sayfa.Cell(r, "J").Value = belge.ToplamIsGunu;
            // K: Devam Etmediği Günler bilinçli olarak boş bırakılır
            if (belge.YurtdisiStajiMi != null)
                sayfa.Cell(r, "L").Value = belge.YurtdisiStajiMi.Value ? "E" : "H";

            string isletme = string.IsNullOrWhiteSpace(belge.FirmaAdresi)
                ? belge.FirmaAdi.Trim()
                : $"{belge.FirmaAdi.Trim()} - {belge.FirmaAdresi.Trim()}";
            var isletmeHucresi = sayfa.Cell(r, "M");
            isletmeHucresi.Value = isletme;
            isletmeHucresi.Style.Alignment.WrapText = true;

            // Uzun işletme adresi kesilmesin: satır yüksekliği tahmini satır sayısına göre artırılır
            int satirSayisi = Math.Max(1, (int)Math.Ceiling(isletme.Length / (double)SatirBasinaKarakter));
            satirSayisi = Math.Max(satirSayisi, tc.GetString().Split('\n').Length);
            sayfa.Row(r).Height = VeriSatiriYuksekligi * satirSayisi;
        }

        private static void TarihYaz(IXLCell hucre, DateTime tarih)
        {
            if (tarih == default) return; // belgede okunamamış tarih boş kalır
            hucre.Value = tarih.Date;
            hucre.Style.DateFormat.Format = "dd.MM.yyyy";
        }

        private static void EtiketinYaninaYaz(IXLWorksheet sayfa, int sonVeriSatiri, string etiketBasi, XLCellValue deger,
                                              string? bicim = null)
        {
            var etiket = sayfa.Column("C").CellsUsed()
                .FirstOrDefault(h => h.Address.RowNumber > sonVeriSatiri && h.GetString().TrimStart().StartsWith(etiketBasi, StringComparison.Ordinal));
            if (etiket == null) return;

            var hucre = etiket.CellRight();
            hucre.Value = deger;
            if (bicim != null) hucre.Style.DateFormat.Format = bicim;
        }

        // Excel sayfa adı en fazla 31 karakter olabilir ve : \ / ? * [ ] içeremez
        private static string SayfaAdi(string bolum, int sira)
        {
            string ad = Regex.Replace(bolum.Length > 0 ? bolum : $"Bölüm {sira + 1}", @"[:\\/?*\[\]]", " ");
            ad = $"Ek17 {ad}";
            return ad.Length > 31 ? ad[..31] : ad;
        }
    }
}
