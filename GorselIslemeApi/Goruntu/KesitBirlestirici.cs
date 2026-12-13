using GorselIslemeApi.Modeller;
using OpenCvSharp;

namespace GorselIslemeApi.Goruntu
{
    // Bütün değer hücresi kesitlerini tek bir görüntüde alt alta birleştirir; OCR'a belge başına
    // tek istek gider. Her kesitin soluna temiz bir yazı tipiyle alan numarası ("07:") yazılır,
    // OCR cevabındaki satırlar bu numaralarla alanlara eşlenir (NumaraliMetinCozucu).
    public static class KesitBirlestirici
    {
        private const HersheyFonts YaziTipi = HersheyFonts.HersheyDuplex;
        private const double YaziOlcegi = 1.5;
        private const int YaziKalinligi = 2;

        public static string Numara(int no) => $"{no:00}:";

        public static Mat Birlestir(Mat duz, IReadOnlyList<(int No, Rect Hucre)> kesitler, GoruntuEsikleri esik)
        {
            var parcalar = new List<(int No, Mat Goruntu)>();
            try
            {
                foreach (var (no, hucre) in kesitler)
                    parcalar.Add((no, KesitHazirla(duz, hucre, esik)));

                int bosluk = esik.OcrKesitAraligiPx;
                int numaraSutunu = esik.OcrNumaraSutunuPx;
                int genislik = numaraSutunu + (parcalar.Count == 0 ? 1 : parcalar.Max(p => p.Goruntu.Width)) + bosluk;
                int yukseklik = bosluk + parcalar.Sum(p => p.Goruntu.Height + bosluk);

                var tuval = new Mat(yukseklik, genislik, MatType.CV_8UC1, Scalar.White);
                int y = bosluk;
                foreach (var (no, goruntu) in parcalar)
                {
                    goruntu.CopyTo(new Mat(tuval, new Rect(numaraSutunu, y, goruntu.Width, goruntu.Height)));

                    // Numara, kesitteki ilk yazı satırının hizasına yazılır; böylece OCR numarayı
                    // ve değeri aynı satır olarak okur ("07: 220101001")
                    var boyut = Cv2.GetTextSize(Numara(no), YaziTipi, YaziOlcegi, YaziKalinligi, out _);
                    int ilkSatir = IlkYaziSatiri(goruntu, esik);
                    int tabanCizgisi = y + Math.Min(goruntu.Height, Math.Max(ilkSatir, 0) + boyut.Height + 4);
                    Cv2.PutText(tuval, Numara(no), new Point(10, tabanCizgisi), YaziTipi, YaziOlcegi, Scalar.Black,
                                YaziKalinligi, LineTypes.AntiAlias);

                    y += goruntu.Height + bosluk;
                }
                return tuval;
            }
            finally
            {
                foreach (var p in parcalar) p.Goruntu.Dispose();
            }
        }

        // Kesit: kenar çizgileri girmesin diye içeriden kesilir, ekran deseni için hafif
        // bulanıklaştırılır ve büyütülür (küçük yazıyı OCR daha iyi okur)
        private static Mat KesitHazirla(Mat duz, Rect hucre, GoruntuEsikleri esik)
        {
            var kesit = SayfaKalibrasyonu.Daralt(hucre, esik.OcrHucrePayiPx) & new Rect(0, 0, duz.Width, duz.Height);
            using var alt = new Mat(duz, kesit);
            using var bulanik = SayfaKalibrasyonu.Bulaniklastir(alt, esik);
            var buyuk = new Mat();
            Cv2.Resize(bulanik, buyuk, new Size(), esik.OcrHucreBuyutme, esik.OcrHucreBuyutme, InterpolationFlags.Cubic);
            return buyuk;
        }

        // Koyu piksel oranı %2'yi geçen ilk satır (yazının üst kenarı); bulunamazsa 0
        private static int IlkYaziSatiri(Mat goruntu, GoruntuEsikleri esik)
        {
            using var koyu = new Mat();
            Cv2.Threshold(goruntu, koyu, esik.MurekkepGriEsigi, 255, ThresholdTypes.BinaryInv);
            for (int satir = 0; satir < koyu.Rows; satir++)
            {
                using var dilim = koyu.Row(satir);
                if (Cv2.CountNonZero(dilim) > koyu.Cols * 0.02) return satir;
            }
            return 0;
        }
    }
}
