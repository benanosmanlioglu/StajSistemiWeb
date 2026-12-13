// Bu yapı, staj belgesinin sisteme yüklenişinden onay veya ret aşamasına kadar 
// geçtiği tüm adımları ve izin durumlarını yönetmek için kullanılır.

namespace StajSistemi.Modeller
{
    public enum BelgeStatusu
    {
        Yuklendi,      
        Inceleniyor,    
        HataliVeyaEksik,
        Onaylandi,      
        Tamamlandi
    }

    // Statünün ekranda nasıl görüneceği tek yerde tanımlanır (iki panel de bunu kullanır).
    // "this BelgeStatusu" yazıldığı için durum.Metin() şeklinde çağrılabilir (extension method).
    public static class BelgeStatusuGosterim
    {
        public static string Metin(this BelgeStatusu durum) => durum switch
        {
            BelgeStatusu.Yuklendi        => "Yüklendi",
            BelgeStatusu.Inceleniyor     => "İnceleniyor",
            BelgeStatusu.HataliVeyaEksik => "Hatalı / Eksik",
            BelgeStatusu.Onaylandi       => "Onaylandı",
            BelgeStatusu.Tamamlandi      => "Tamamlandı",
            _                            => durum.ToString()
        };

        public static string RozetSinifi(this BelgeStatusu durum) => durum switch
        {
            BelgeStatusu.Tamamlandi      => "bg-success",
            BelgeStatusu.Onaylandi       => "bg-success",
            BelgeStatusu.HataliVeyaEksik => "bg-danger",
            BelgeStatusu.Inceleniyor     => "bg-warning text-dark",
            _                            => "bg-secondary"
        };
    }

    // Google Form otomatik gönderiminin durumu (4.6)
    public enum GoogleFormDurumu
    {
        Gonderilmedi,
        Gonderildi,
        Basarisiz
    }
}