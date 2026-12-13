using GorselIslemeApi.Modeller;
using OpenCvSharp;

namespace GorselIslemeApi.Goruntu
{
    // Mürekkep oranı: bir bölgedeki koyu piksellerin bölge alanına oranı.
    // Dolu/boş alan, işaretli kutu, kaşe/imza ve onay kısımları bu orana göre belirlenir.
    public static class MurekkepAnalizi
    {
        // maskelenecekler: bölgede basılı olan şablon yazılarının kutuları; bunlar sayılmaz
        public static double Oran(Mat murekkep, Rect bolge, IEnumerable<Rect>? maskelenecekler = null)
        {
            bolge = Kirp(bolge, murekkep);
            if (bolge.Width <= 0 || bolge.Height <= 0) return 0;

            using var parca = new Mat(murekkep, bolge).Clone();
            if (maskelenecekler != null)
            {
                foreach (var m in maskelenecekler)
                {
                    var kesisim = m & bolge;
                    if (kesisim.Width <= 0 || kesisim.Height <= 0) continue;
                    var yerel = new Rect(kesisim.X - bolge.X, kesisim.Y - bolge.Y, kesisim.Width, kesisim.Height);
                    parca[yerel].SetTo(Scalar.Black);
                }
            }

            return (double)Cv2.CountNonZero(parca) / (bolge.Width * bolge.Height);
        }

        // Hücre içindeki kare onay kutularını bulur, soldan sağa sıralı döndürür.
        // Sonuç: her kutu için işaretli mi? Beklenen sayıda kutu bulunamazsa null.
        public static List<bool>? KutulariOku(Mat murekkep, Rect hucre, int beklenenSayi, GoruntuEsikleri esik)
        {
            hucre = Kirp(hucre, murekkep);
            if (hucre.Width <= 0 || hucre.Height <= 0) return null;

            using var parca = new Mat(murekkep, hucre).Clone();
            Cv2.FindContours(parca, out Point[][] konturlar, out _, RetrievalModes.List, ContourApproximationModes.ApproxSimple);

            var adaylar = konturlar
                .Select(k => new { Kutu = Cv2.BoundingRect(k), Alan = Cv2.ContourArea(k) })
                .Where(x => x.Kutu.Width >= esik.KutuMinPx && x.Kutu.Width <= esik.KutuMaksPx
                         && x.Kutu.Height >= esik.KutuMinPx && x.Kutu.Height <= esik.KutuMaksPx)
                .Where(x => x.Kutu.Width / (double)x.Kutu.Height is > 0.7 and < 1.4)
                .Where(x => x.Alan / (x.Kutu.Width * x.Kutu.Height) > 0.6) // kare çerçeve: kontur alanı ≈ dikdörtgen alanı
                .OrderByDescending(x => x.Alan)
                .Select(x => x.Kutu)
                .ToList();

            // Aynı karenin iç ve dış konturu ikişer kez bulunur: merkezi başka bir kutunun içinde kalan atılır
            var kutular = new List<Rect>();
            foreach (var aday in adaylar)
                if (!kutular.Any(k => k.Contains(SayfaKalibrasyonu.Merkez(aday)))) kutular.Add(aday);

            if (kutular.Count > beklenenSayi)
            {
                // Fazla aday varsa boyutu ortancaya en yakın olanlar kutudur
                double ortanca = kutular.Select(k => (double)k.Width).OrderBy(w => w).ElementAt(kutular.Count / 2);
                kutular = kutular.OrderBy(k => Math.Abs(k.Width - ortanca)).Take(beklenenSayi).ToList();
            }

            if (kutular.Count != beklenenSayi) return null;

            // Resmi formda kutular alt alta dizilidir (1-☐ … 6-☐): dikey yayılım büyükse yukarıdan aşağıya,
            // değilse soldan sağa numaralanır
            bool altAlta = kutular.Max(k => k.Y) - kutular.Min(k => k.Y) > kutular.Max(k => k.X) - kutular.Min(k => k.X);
            return kutular
                .OrderBy(k => altAlta ? k.Y : k.X)
                .Select(k =>
                {
                    int pay = Math.Max(2, k.Width / 4); // kutu çerçevesi sayılmasın
                    var ic = new Rect(k.X + pay, k.Y + pay, Math.Max(1, k.Width - 2 * pay), Math.Max(1, k.Height - 2 * pay));
                    using var icParca = new Mat(parca, ic);
                    return Cv2.CountNonZero(icParca) / (double)(ic.Width * ic.Height) >= esik.KutuIsaretEsigi;
                })
                .ToList();
        }

        private static Rect Kirp(Rect r, Mat m) => r & new Rect(0, 0, m.Width, m.Height);
    }
}
