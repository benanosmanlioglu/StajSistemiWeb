using GorselIslemeApi.Goruntu;
using GorselIslemeApi.Modeller;
using OpenCvSharp;
using SkiaSharp;
using UglyToad.PdfPig;

namespace GorselIslemeApi.Okuyucular
{
    // PDF: ilk sayfada metin varsa kelimeler ve konumları doğrudan PDF'ten alınır (OCR gerekmez);
    // metin yoksa (taranmış PDF) sayfa görüntüye çevrilip OCR okuyucusuna gönderilir.
    // Her iki durumda da tablo/hücre yapısı ve kutu/kaşe/onay analizi görüntü üzerinden yapılır.
    public class PdfBelgeOkuyucu : IBelgeOkuyucu
    {
        private readonly GoruntuAnalizcisi _analizci;
        private readonly OcrBelgeOkuyucu _ocrOkuyucu;

        public PdfBelgeOkuyucu(GoruntuAnalizcisi analizci, OcrBelgeOkuyucu ocrOkuyucu)
        {
            _analizci = analizci;
            _ocrOkuyucu = ocrOkuyucu;
        }

        public IReadOnlyCollection<string> Uzantilar => new[] { ".pdf" };

        public async Task<AnalizSonucu> OkuAsync(byte[] icerik, CancellationToken iptal)
        {
            var esik = _analizci.Esikler;

            List<(string Metin, double Sol, double Ust, double Sag, double Alt)> pdfKelimeleri;
            double sayfaYuksekligi, sayfaGenisligi;
            try
            {
                using var pdf = PdfDocument.Open(icerik);
                var sayfa = pdf.GetPage(1);
                sayfaYuksekligi = sayfa.Height;
                sayfaGenisligi = sayfa.Width;
                pdfKelimeleri = sayfa.GetWords()
                    .Select(k => (k.Text, k.BoundingBox.Left, k.BoundingBox.Top, k.BoundingBox.Right, k.BoundingBox.Bottom))
                    .ToList();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                var hata = new AnalizSonucu { BelgeOkunabildi = false, Kaynak = "pdf" };
                hata.Hatalar.Add("PDF dosyası açılamadı, dosya bozuk veya şifreli olabilir.");
                return hata;
            }

            using var goruntu = SayfayiGoruntuyeCevir(icerik, esik.PdfDpi);

            int harfSayisi = pdfKelimeleri.Sum(k => k.Metin.Count(char.IsLetter));
            if (harfSayisi < esik.MetinliPdfMinHarf)
            {
                var ocrSonucu = await _ocrOkuyucu.GoruntuyuOkuAsync(goruntu, iptal);
                ocrSonucu.Kaynak = "pdf-tarama→ocr";
                return ocrSonucu;
            }

            // Metinli PDF: sayfa eğik değildir, sadece şablon genişliğine ölçeklenir.
            // PDF koordinatı (nokta, sol-alt köşe) → piksel (sol-üst köşe)
            using var gri = SayfaKalibrasyonu.GriyeCevirVeOlcekle(goruntu, esik, out _);
            double x = gri.Width / sayfaGenisligi;
            double y = gri.Height / sayfaYuksekligi;

            var kelimeler = pdfKelimeleri.Select(k => new SayfaKelimesi
            {
                Metin = k.Metin,
                Bolge = new Rect((int)(k.Sol * x), (int)((sayfaYuksekligi - k.Ust) * y),
                                 Math.Max(1, (int)((k.Sag - k.Sol) * x)), Math.Max(1, (int)((k.Ust - k.Alt) * y)))
            }).ToList();

            return _analizci.Analiz(gri, kelimeler, "pdf-metin");
        }

        private static Mat SayfayiGoruntuyeCevir(byte[] pdf, int dpi)
        {
            using SKBitmap bitmap = PDFtoImage.Conversion.ToImage(pdf, 0, null, new PDFtoImage.RenderOptions { Dpi = dpi, WithAspectRatio = true, BackgroundColor = SKColors.White });
            using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            return Cv2.ImDecode(png.ToArray(), ImreadModes.Color);
        }
    }
}
