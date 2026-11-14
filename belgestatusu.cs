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
}