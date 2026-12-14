using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using StajSistemi.Dogrulama.Kurallar;
using StajSistemi.Modeller;
using StajSistemi.Veri;

namespace StajSistemi.Servisler
{
    // "Hesap Oluştur" formunda ve öğrencinin panelden hesap bilgilerini düzelttiği formda girilen bilgiler.
    // Boş bırakılan kutular model bağlamada null gelir; Temizle() hepsini kırpıp boş metne çevirir.
    public class HesapBilgileri
    {
        public string? Ad { get; set; }
        public string? Soyad { get; set; }
        public string? Uyruk { get; set; } = "TC";
        public string? TcKimlikNo { get; set; }
        public string? OgrenciNo { get; set; }
        public DateTime? DogumTarihi { get; set; }
        public string? Bolum { get; set; }
        public string? Eposta { get; set; }
        public string? Telefon { get; set; }
        public string? Adres { get; set; }
        public int? SaglikYardimStatusu { get; set; }
        public int? OncekiStajGunu { get; set; }

        public void Temizle()
        {
            Ad = Ad?.Trim() ?? string.Empty;
            Soyad = Soyad?.Trim() ?? string.Empty;
            TcKimlikNo = TcKimlikNo?.Replace(" ", "") ?? string.Empty;
            OgrenciNo = OgrenciNo?.Replace(" ", "") ?? string.Empty;
            Bolum = Bolum?.Trim() ?? string.Empty;
            Eposta = Eposta?.Trim() ?? string.Empty;
            Telefon = Telefon?.Trim() ?? string.Empty;
            Adres = Adres?.Trim() ?? string.Empty;

            // Uyruk tek biçimde saklanır: "TC" ya da "Yabancı"
            Uyruk = UyrukCevirici.TryCevir(Uyruk, out var uyruk)
                ? (uyruk == UyrukTuru.Yabanci ? "Yabancı" : "TC")
                : Uyruk?.Trim() ?? string.Empty;
        }

        public static HesapBilgileri OgrencidenOlustur(Ogrenci o) => new()
        {
            Ad = o.Ad,
            Soyad = o.Soyad,
            Uyruk = o.Uyruk,
            TcKimlikNo = o.TcKimlikNo,
            OgrenciNo = o.OgrenciNo,
            DogumTarihi = o.DogumTarihi,
            Bolum = o.Bolum,
            Eposta = o.Eposta,
            Telefon = o.Telefon,
            Adres = o.Adres,
            SaglikYardimStatusu = o.SaglikYardimStatusu,
            OncekiStajGunu = o.TamamlananStajGunu
        };

        // Denetimden geçmiş bilgilerle yeni hesap (Id'yi veri tabanı verir)
        public Ogrenci YeniOgrenci(string parolaOzeti) => new(
            0, Eposta!, parolaOzeti, TcKimlikNo!, OgrenciNo!, Ad!, Soyad!, Uyruk!, Bolum!,
            DogumTarihi!.Value.Date, Adres!, Telefon!, OncekiStajGunu!.Value, SaglikYardimStatusu!.Value);

        public void OgrenciyeAktar(Ogrenci o) => o.BilgileriGuncelle(
            Eposta!, TcKimlikNo!, OgrenciNo!, Ad!, Soyad!, Uyruk!, Bolum!,
            DogumTarihi!.Value.Date, Adres!, Telefon!, OncekiStajGunu!.Value, SaglikYardimStatusu!.Value);
    }

    // Hesap oluşturma ve hesap bilgisi düzeltme kuralları. Ek-16 kurallarıyla aynı denetimler kullanılır:
    // TC algoritması (TcKimlikDogrulayici), telefon / e-posta biçimi ve adres parçaları (IletisimBilgisiDogrulayici).
    // Bütün hatalar tek seferde listelenir.
    public static class HesapKayitDenetimi
    {
        public const int EnKisaSifre = 8;

        private static readonly Regex AdBicimi = new(@"^\p{L}[\p{L} '\-]*$");

        // Temizle() çağrılmış bilgilerin biçim kuralları (veri tabanına bakmaz)
        public static List<string> BilgileriDenetle(HesapBilgileri b)
        {
            var hatalar = new List<string>();

            if (string.IsNullOrEmpty(b.Ad)) hatalar.Add("Ad boş bırakılamaz.");
            else if (!AdBicimi.IsMatch(b.Ad)) hatalar.Add("Ad yalnızca harflerden oluşmalıdır.");
            if (string.IsNullOrEmpty(b.Soyad)) hatalar.Add("Soyad boş bırakılamaz.");
            else if (!AdBicimi.IsMatch(b.Soyad)) hatalar.Add("Soyad yalnızca harflerden oluşmalıdır.");

            // Uyruk ve kimlik no: T.C. vatandaşında resmi algoritma, yabancıda 99 ile başlayan 11 hane
            if (!UyrukCevirici.TryCevir(b.Uyruk, out var uyruk))
                hatalar.Add("Uyruk seçin (T.C. ya da Yabancı).");
            else if (string.IsNullOrEmpty(b.TcKimlikNo))
                hatalar.Add("T.C. / yabancı kimlik numarası boş bırakılamaz.");
            else if (b.TcKimlikNo!.Length != 11 || !b.TcKimlikNo.All(char.IsAsciiDigit))
                hatalar.Add("Kimlik numarası 11 haneli rakamlardan oluşmalıdır.");
            else if (uyruk == UyrukTuru.Yabanci && !b.TcKimlikNo.StartsWith("99"))
                hatalar.Add("Yabancı uyruklu öğrencilerin kimlik numarası '99' ile başlamalıdır.");
            else if (uyruk == UyrukTuru.TC && b.TcKimlikNo.StartsWith("0"))
                hatalar.Add("T.C. Kimlik numarası '0' ile başlayamaz.");
            else if (uyruk == UyrukTuru.TC && !TcKimlikDogrulayici.AlgoritmayaUyarMi(b.TcKimlikNo))
                hatalar.Add("Girilen T.C. Kimlik numarası resmi doğrulama algoritmasına uymuyor.");

            if (string.IsNullOrEmpty(b.OgrenciNo)) hatalar.Add("Öğrenci numarası boş bırakılamaz.");
            else if (!b.OgrenciNo.All(char.IsAsciiDigit)) hatalar.Add("Öğrenci numarası yalnızca rakamlardan oluşmalıdır.");

            if (b.DogumTarihi == null) hatalar.Add("Doğum tarihi boş bırakılamaz.");
            else if (b.DogumTarihi.Value.Date >= DateTime.Today || b.DogumTarihi.Value.Year < 1900)
                hatalar.Add("Doğum tarihi geçerli değil.");

            if (string.IsNullOrEmpty(b.Bolum)) hatalar.Add("Bölüm boş bırakılamaz.");

            // Ek-16'daki biçim kurallarının aynısı
            IletisimBilgisiDogrulayici.TelefonVeEpostayiDenetle(b.Telefon, b.Eposta, hatalar);
            IletisimBilgisiDogrulayici.AdresiDenetle(b.Adres, hatalar);

            if (b.SaglikYardimStatusu is not (>= 1 and <= 6))
                hatalar.Add("Sağlık yardım statüsü seçin (1-6).");

            if (b.OncekiStajGunu == null) hatalar.Add("Daha önce yapılan staj gün sayısı boş bırakılamaz (staj yapmadıysanız 0).");
            else if (b.OncekiStajGunu < 0) hatalar.Add("Daha önce yapılan staj gün sayısı negatif olamaz.");

            return hatalar;
        }

        // En az 8 karakter, en az bir harf ve bir rakam; tekrarı aynı olmalı
        public static List<string> SifreyiDenetle(string? sifre, string? tekrar)
        {
            var hatalar = new List<string>();
            if (string.IsNullOrEmpty(sifre))
            {
                hatalar.Add("Şifre boş bırakılamaz.");
                return hatalar;
            }
            if (sifre.Length < EnKisaSifre || !sifre.Any(char.IsLetter) || !sifre.Any(char.IsDigit))
                hatalar.Add($"Şifre en az {EnKisaSifre} karakter olmalı, en az bir harf ve bir rakam içermelidir.");
            if (sifre != tekrar)
                hatalar.Add("Şifre ile şifre tekrarı aynı değil.");
            return hatalar;
        }

        // E-posta (yönetici dahil bütün hesaplarda), öğrenci no ve kimlik no başka bir hesapta kayıtlı olmamalı.
        // Hesap düzeltmede öğrencinin kendi hesabı (haricKullaniciId) sayılmaz.
        public static async Task<List<string>> TekrarlariDenetleAsync(StajDbContext db, HesapBilgileri b, int? haricKullaniciId = null)
        {
            var hatalar = new List<string>();
            int harici = haricKullaniciId ?? 0;
            string epostaKucuk = (b.Eposta ?? "").ToLowerInvariant();

            if (epostaKucuk.Length > 0 && await db.Kullanicilar.AnyAsync(k => k.Id != harici && k.Eposta.ToLower() == epostaKucuk))
                hatalar.Add("Bu e-posta adresiyle açılmış bir hesap var.");
            if (!string.IsNullOrEmpty(b.OgrenciNo) && await db.Ogrenciler.AnyAsync(o => o.Id != harici && o.OgrenciNo == b.OgrenciNo))
                hatalar.Add("Bu öğrenci numarasıyla açılmış bir hesap var.");
            if (!string.IsNullOrEmpty(b.TcKimlikNo) && await db.Ogrenciler.AnyAsync(o => o.Id != harici && o.TcKimlikNo == b.TcKimlikNo))
                hatalar.Add("Bu kimlik numarasıyla açılmış bir hesap var.");

            return hatalar;
        }
    }
}
