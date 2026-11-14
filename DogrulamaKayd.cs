using System;
using System.ComponentModel.DataAnnotations;
using StajSistemi.Dogrulama.Kurallar;

namespace StajSistemi.Modeller
{
    public class DogrulamaKaydi
    {
        [Key]
        public int Id { get; set; }

        // Hangi belge denetlendi?
        public int BelgeId { get; set; }

        // Denetlenen belgenin ait olduğu öğrenci numarası
        public string OgrenciNo { get; set; } = string.Empty;

        // Çalıştırılan kuralın adı
        public string KuralAdi { get; set; } = string.Empty;

        // Başarılı mı geçti, kaldı mı?
        public bool Basarili { get; set; }

        // Varsa dönen hata mesajı
        public string? HataMesaji { get; set; }

        // Varsa dönen uyarı mesajı
        public string? UyariMesaji { get; set; }

        // Denetimin yapıldığı tarih ve saat
        public DateTime DenetimZamani { get; set; } = DateTime.Now;

        // Parametresiz kurucu (Entity Framework için gereklidir)
        public DogrulamaKaydi() { }

        // KuralSonucu'ndan hızlıca log nesnesi üreten yapıcı metot
        public DogrulamaKaydi(int belgeId, string ogrenciNo, KuralSonucu sonuc)
        {
            BelgeId = belgeId;
            OgrenciNo = ogrenciNo;
            KuralAdi = sonuc.KuralAdi;
            Basarili = sonuc.Basarili;
            HataMesaji = sonuc.HataMesaji;
            UyariMesaji = sonuc.UyariMesaji;
            DenetimZamani = sonuc.DenetimZamani;
        }
    }
}