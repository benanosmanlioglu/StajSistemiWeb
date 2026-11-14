using StajSistemi.Modeller;

namespace StajSistemi.Dogrulama.Kurallar
{
    public interface IKuralDenetleyici
    {
        string KuralAdi { get; }
        KuralSonucu Dogrula(Ek16Belgesi belge, Ogrenci ogrenci);
    }
}