using GorselIslemeApi.Modeller;
using OpenCvSharp;

namespace GorselIslemeApi.Goruntu
{
    // Sayfada bulunan bir tablo: dış çerçevesi ve satır satır hücre dikdörtgenleri
    public class TespitEdilenTablo
    {
        public Rect Cerceve { get; set; }
        public List<List<Rect>> Satirlar { get; set; } = new();
    }

    // Taranmış / görüntüye çevrilmiş sayfayı resmi şablona hizalar:
    //  1) Sayfa şablon genişliğine ölçeklenir (eşikler bu ölçeğe göre ayarlıdır)
    //  2) Eğiklik tablo çizgilerinin açısından bulunup düzeltilir
    //  3) Hafif bulanıklaştırmadan sonra tablo çizgileri morfolojik işlemlerle ayrılır,
    //     tablolar ve hücreler bulunur
    public static class SayfaKalibrasyonu
    {
        public static Mat GriyeCevirVeOlcekle(Mat goruntu, GoruntuEsikleri esik, out double olcek)
        {
            using var gri = new Mat();
            if (goruntu.Channels() == 1) goruntu.CopyTo(gri);
            else if (goruntu.Channels() == 4) Cv2.CvtColor(goruntu, gri, ColorConversionCodes.BGRA2GRAY);
            else Cv2.CvtColor(goruntu, gri, ColorConversionCodes.BGR2GRAY);

            olcek = (double)esik.SablonGenislikPx / gri.Width;
            var sonuc = new Mat();
            Cv2.Resize(gri, sonuc, new Size(esik.SablonGenislikPx, (int)Math.Round(gri.Height * olcek)),
                       0, 0, olcek < 1 ? InterpolationFlags.Area : InterpolationFlags.Cubic);
            return sonuc;
        }

        // Eğikliği düzeltilmiş yeni bir gri görüntü döndürür (gerekmiyorsa kopyası)
        public static Mat EgiklikDuzelt(Mat gri, GoruntuEsikleri esik, out double aci)
        {
            aci = KucuktenAciOlc(gri, esik);
            if (Math.Abs(aci) < esik.EgiklikDuzeltmeMinDerece || Math.Abs(aci) > esik.EgiklikDuzeltmeMaksDerece)
            {
                aci = 0;
                return gri.Clone();
            }

            // Dönüş yönü OpenCV sürümüne göre değişebildiği için iki yön denenir, daha düz olan seçilir
            var birinci = Dondur(gri, aci);
            if (Math.Abs(KucuktenAciOlc(birinci, esik)) <= Math.Abs(aci) / 2) return birinci;

            birinci.Dispose();
            aci = -aci;
            return Dondur(gri, aci);
        }

        // Hough çizgi araması piksel sayısıyla yavaşlar: açı küçültülmüş kopyada ölçülür
        // (açı ölçekten bağımsızdır), döndürme tam boyutlu görüntüye uygulanır
        private static double KucuktenAciOlc(Mat gri, GoruntuEsikleri esik)
        {
            if (esik.EgiklikOlcumGenislikPx <= 0 || gri.Width <= esik.EgiklikOlcumGenislikPx)
                return TabloCizgisiAcisi(gri, esik);

            double oran = (double)esik.EgiklikOlcumGenislikPx / gri.Width;
            using var kucuk = new Mat();
            Cv2.Resize(gri, kucuk, new Size(esik.EgiklikOlcumGenislikPx, (int)Math.Round(gri.Height * oran)),
                       0, 0, InterpolationFlags.Area);
            return TabloCizgisiAcisi(kucuk, esik);
        }

        private static Mat Dondur(Mat gri, double aci)
        {
            var merkez = new Point2f(gri.Width / 2f, gri.Height / 2f);
            using var matris = Cv2.GetRotationMatrix2D(merkez, aci, 1.0);
            var sonuc = new Mat();
            Cv2.WarpAffine(gri, sonuc, matris, gri.Size(), InterpolationFlags.Linear, BorderTypes.Constant, Scalar.White);
            return sonuc;
        }

        // Eğiklik sayfa kenarından değil, tablo çizgilerinden ölçülür: fotoğrafta sayfa kenarı
        // (ya da ekranın kenarı) güvenilir değildir. Uzun ve yataya yakın çizgiler (Hough) bulunur,
        // açılarının ortancası alınır. Çizgi bulunamazsa 0 döner.
        public static double TabloCizgisiAcisi(Mat gri, GoruntuEsikleri esik)
        {
            using var bulanik = Bulaniklastir(gri, esik);
            using var ikili = new Mat();
            Cv2.AdaptiveThreshold(bulanik, ikili, 255, AdaptiveThresholdTypes.MeanC, ThresholdTypes.BinaryInv, 15, 10);

            // Tablolar sayfa genişliğinin en az TabloMinGenislikOrani kadarıdır; çizgi de en az bunun yarısı uzunlukta aranır
            double minUzunluk = gri.Width * esik.TabloMinGenislikOrani / 2;
            var cizgiler = Cv2.HoughLinesP(ikili, 1, Math.PI / 1800, (int)(minUzunluk / 2), minUzunluk, 10);

            var acilar = cizgiler
                .Select(c => Math.Atan2(c.P2.Y - c.P1.Y, c.P2.X - c.P1.X) * 180 / Math.PI)
                .Select(a => a > 90 ? a - 180 : a < -90 ? a + 180 : a)
                .Where(a => Math.Abs(a) <= esik.EgiklikDuzeltmeMaksDerece)
                .OrderBy(a => a)
                .ToList();

            return acilar.Count == 0 ? 0 : acilar[acilar.Count / 2];
        }

        // Fotoğraftaki ince desen (ekran pikselleri, moiré) çizgi sanılmasın diye hafif bulanıklaştırma
        public static Mat Bulaniklastir(Mat gri, GoruntuEsikleri esik)
        {
            int k = esik.TabloBulanikCekirdekPx;
            if (k <= 1) return gri.Clone();
            if (k % 2 == 0) k++;
            var sonuc = new Mat();
            Cv2.GaussianBlur(gri, sonuc, new Size(k, k), 0);
            return sonuc;
        }

        // Mürekkep maskesi: koyu pikseller 255, zemin 0
        public static Mat MurekkepMaskesi(Mat gri, GoruntuEsikleri esik)
        {
            var maske = new Mat();
            Cv2.Threshold(gri, maske, esik.MurekkepGriEsigi, 255, ThresholdTypes.BinaryInv);
            return maske;
        }

        public static List<TespitEdilenTablo> TablolariBul(Mat gri, GoruntuEsikleri esik)
        {
            using var bulanik = Bulaniklastir(gri, esik);
            using var ikili = new Mat();
            Cv2.AdaptiveThreshold(bulanik, ikili, 255, AdaptiveThresholdTypes.MeanC, ThresholdTypes.BinaryInv, 15, 10);

            // Uzun yatay ve dikey çizgiler dışında kalan her şey (yazılar) silinir
            using var yatay = new Mat();
            using var dikey = new Mat();
            using (var yatayCekirdek = Cv2.GetStructuringElement(MorphShapes.Rect, new Size(esik.YatayCizgiMinPx, 1)))
                Cv2.MorphologyEx(ikili, yatay, MorphTypes.Open, yatayCekirdek);
            using (var dikeyCekirdek = Cv2.GetStructuringElement(MorphShapes.Rect, new Size(1, esik.DikeyCizgiMinPx)))
                Cv2.MorphologyEx(ikili, dikey, MorphTypes.Open, dikeyCekirdek);

            using var izgara = new Mat();
            Cv2.BitwiseOr(yatay, dikey, izgara);
            // Kopuk çizgi parçaları birleştirilir (fotoğrafta / döndürülmüş sayfada çizgiler yer yer kopar)
            using (var kucuk = Cv2.GetStructuringElement(MorphShapes.Rect, new Size(esik.IzgaraBirlestirmePx, esik.IzgaraBirlestirmePx)))
                Cv2.Dilate(izgara, izgara, kucuk);

            // Tablolar: ızgaranın dış konturları
            Cv2.FindContours(izgara, out Point[][] dislar, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
            var tablolar = dislar
                .Select(Cv2.BoundingRect)
                .Where(r => r.Width >= gri.Width * esik.TabloMinGenislikOrani)
                .OrderBy(r => r.Y)
                .Select(r => new TespitEdilenTablo { Cerceve = r })
                .ToList();

            // Hücreler: ızgaradaki delikler (CCOMP hiyerarşisinde ebeveyni olan konturlar)
            Cv2.FindContours(izgara, out Point[][] konturlar, out HierarchyIndex[] hiyerarsi,
                             RetrievalModes.CComp, ContourApproximationModes.ApproxSimple);

            var hucreler = new List<Rect>();
            for (int i = 0; i < konturlar.Length; i++)
            {
                if (hiyerarsi[i].Parent < 0) continue;
                var r = Cv2.BoundingRect(konturlar[i]);
                if (r.Width >= esik.HucreMinPx && r.Height >= esik.HucreMinPx) hucreler.Add(r);
            }

            foreach (var tablo in tablolar)
            {
                var icindekiler = hucreler.Where(h => tablo.Cerceve.Contains(Merkez(h))).OrderBy(h => h.Y).ToList();
                tablo.Satirlar = SatirlaraAyir(icindekiler, esik);
            }

            return tablolar;
        }

        // Hücreler soldan sağa zincirlenerek satırlara ayrılır: bir hücre, sağ kenarı kendi sol kenarına
        // bitişik ve üst kenarı kendisininkine yakın olan hücrenin satırına eklenir. Kâğıt fotoğrafında
        // perspektif yüzünden satırın iki ucu arasında 20 px'e yakın fark olur; komşu hücreler arasında ise
        // fark küçüktür. Satırın solunda birden çok satırı kaplayan (birleşik) hücre varsa o hücre bu satırın
        // da başına eklenir, böylece sütun numaraları şablondakiyle aynı kalır.
        private static List<List<Rect>> SatirlaraAyir(List<Rect> hucreler, GoruntuEsikleri esik)
        {
            int aralik = esik.KomsuHucreAraligiPx;
            bool Bitisik(Rect sol, Rect sag) => Math.Abs(sag.X - sol.Right) <= aralik;

            var satirlar = new List<List<Rect>>();
            foreach (var h in hucreler.OrderBy(h => h.X))
            {
                var satir = satirlar.FirstOrDefault(s => Bitisik(s[^1], h) && Math.Abs(s[^1].Y - h.Y) <= esik.SatirToleransPx);
                if (satir != null)
                {
                    satir.Add(h);
                    continue;
                }

                var yeni = new List<Rect> { h };
                for (var ilk = h; ;)
                {
                    int ortaY = ilk.Y + ilk.Height / 2;
                    var birlesik = hucreler.Where(s => Bitisik(s, ilk) && s.Y < ortaY && s.Bottom > ortaY).Cast<Rect?>().FirstOrDefault();
                    if (birlesik == null) break;
                    ilk = birlesik.Value;
                    yeni.Insert(0, ilk);
                }
                satirlar.Add(yeni);
            }
            return satirlar.OrderBy(s => s.Average(h => h.Y + h.Height / 2.0)).ToList();
        }

        public static Point Merkez(Rect r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);

        public static Rect Daralt(Rect r, int pay)
        {
            int x = r.X + pay, y = r.Y + pay;
            int g = Math.Max(1, r.Width - 2 * pay), y2 = Math.Max(1, r.Height - 2 * pay);
            return new Rect(x, y, g, y2);
        }

        // Hücre içinde şablondaki oransal alt bölge
        public static Rect AltBolge(Rect hucre, BolgeAyari ayar) => new(
            hucre.X + (int)(hucre.Width * ayar.X),
            hucre.Y + (int)(hucre.Height * ayar.Y),
            Math.Max(1, (int)(hucre.Width * ayar.Genislik)),
            Math.Max(1, (int)(hucre.Height * ayar.Yukseklik)));
    }
}
