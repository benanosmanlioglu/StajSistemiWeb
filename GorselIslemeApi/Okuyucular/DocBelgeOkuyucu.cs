using System.Diagnostics;
using GorselIslemeApi.Modeller;

namespace GorselIslemeApi.Okuyucular
{
    // Eski Word biçimi (.doc) doğrudan okunamaz. Ayarlarda LibreOffice yolu verilmişse belge
    // önce .docx'e dönüştürülüp DocxBelgeOkuyucu ile okunur; dönüştürülemezse belge reddedilmez,
    // "otomatik okunamadı" sonucu döner.
    public class DocBelgeOkuyucu : IBelgeOkuyucu
    {
        public const string OkunamadiMesaji = "Belge otomatik okunamadı, .docx veya PDF yükleyin.";

        private readonly DocxBelgeOkuyucu _docxOkuyucu;
        private readonly string? _libreOfficeYolu;
        private readonly ILogger<DocBelgeOkuyucu> _gunluk;

        public DocBelgeOkuyucu(DocxBelgeOkuyucu docxOkuyucu, IConfiguration ayarlar, ILogger<DocBelgeOkuyucu> gunluk)
        {
            _docxOkuyucu = docxOkuyucu;
            _libreOfficeYolu = ayarlar["LibreOfficeYolu"];
            _gunluk = gunluk;
        }

        public IReadOnlyCollection<string> Uzantilar => new[] { ".doc" };

        public async Task<AnalizSonucu> OkuAsync(byte[] icerik, CancellationToken iptal)
        {
            byte[]? docx = await DocxeDonusturAsync(icerik, iptal);
            if (docx == null)
            {
                var sonuc = new AnalizSonucu { BelgeOkunabildi = false, Kaynak = "doc" };
                sonuc.Hatalar.Add(OkunamadiMesaji);
                return sonuc;
            }

            var docxSonucu = await _docxOkuyucu.OkuAsync(docx, iptal);
            docxSonucu.Kaynak = "doc→docx";
            return docxSonucu;
        }

        private async Task<byte[]?> DocxeDonusturAsync(byte[] icerik, CancellationToken iptal)
        {
            if (string.IsNullOrWhiteSpace(_libreOfficeYolu) || !File.Exists(_libreOfficeYolu))
                return null;

            string klasor = Path.Combine(Path.GetTempPath(), "gorsel_islem_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(klasor);
            try
            {
                string girdi = Path.Combine(klasor, "belge.doc");
                await File.WriteAllBytesAsync(girdi, icerik, iptal);

                var bilgi = new ProcessStartInfo(_libreOfficeYolu)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                foreach (var arguman in new[] { "--headless", "--convert-to", "docx", "--outdir", klasor, girdi })
                    bilgi.ArgumentList.Add(arguman);

                using var surec = Process.Start(bilgi);
                if (surec == null) return null;

                using var zamanAsimi = CancellationTokenSource.CreateLinkedTokenSource(iptal);
                zamanAsimi.CancelAfter(TimeSpan.FromSeconds(60));
                try
                {
                    await surec.WaitForExitAsync(zamanAsimi.Token);
                }
                catch (OperationCanceledException)
                {
                    surec.Kill(true); // takılan dönüştürme süreci arkada kalmasın
                    throw;
                }

                string cikti = Path.Combine(klasor, "belge.docx");
                return File.Exists(cikti) ? await File.ReadAllBytesAsync(cikti, iptal) : null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !iptal.IsCancellationRequested)
            {
                _gunluk.LogWarning(ex, ".doc dönüştürülemedi");
                return null;
            }
            finally
            {
                try { Directory.Delete(klasor, true); } catch (IOException) { }
            }
        }
    }
}
