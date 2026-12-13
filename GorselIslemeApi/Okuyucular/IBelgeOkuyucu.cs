using GorselIslemeApi.Modeller;

namespace GorselIslemeApi.Okuyucular
{
    // Her dosya türü için ayrı bir okuyucu vardır; uygun okuyucu uzantıya göre seçilir.
    public interface IBelgeOkuyucu
    {
        // ".docx", ".pdf" gibi küçük harfli uzantılar
        IReadOnlyCollection<string> Uzantilar { get; }

        Task<AnalizSonucu> OkuAsync(byte[] icerik, CancellationToken iptal);
    }
}
