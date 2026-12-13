using System.Globalization;
using StajSistemi.Modeller;

namespace StajSistemi.Servisler
{
    // Görüntü işleme servisinin okuduğu ham metinleri Ek16Belgesi alanlarına çevirir
    // (tarih, sayı, E/H, "TC / uyruk", "e-posta / telefon" ayrıştırma).
    // Çevrilemeyen değerler "okunamayan alanlar" listesine yazılır ve raporda görünür.
    public static class Ek16Aktarici
    {
        private static readonly string[] TarihBicimleri = { "dd.MM.yyyy", "d.M.yyyy", "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" };

        // Raporda anahtar yerine gösterilecek alan adları
        public static readonly IReadOnlyDictionary<string, string> AlanAdlari = new Dictionary<string, string>
        {
            ["TcKimlikUyruk"] = "T.C. kimlik no / uyruk",
            ["Bolum"] = "Bölüm",
            ["AdSoyad"] = "Ad soyad",
            ["OncekiStajGunu"] = "Daha önce yapılan staj gün sayısı",
            ["DogumTarihi"] = "Doğum tarihi",
            ["OgretimYili"] = "Öğretim yılı",
            ["OgrenciNo"] = "Öğrenci numarası",
            ["EpostaTelefon"] = "E-posta / telefon",
            ["IkametgahAdresi"] = "İkametgâh adresi",
            ["SaglikYardimStatusu"] = "Sağlık yardım statüsü",
            ["FirmaAdi"] = "Firma adı",
            ["YurtdisiStaji"] = "Yurtdışı stajı (E/H)",
            ["HizmetAlani"] = "Hizmet alanı",
            ["StajBaslamaTarihi"] = "Staj başlama tarihi",
            ["FirmaTelefon"] = "Firma telefon no",
            ["StajBitisTarihi"] = "Staj bitiş tarihi",
            ["FirmaFaks"] = "Firma faks no",
            ["StajGunSayisi"] = "Staj gün sayısı",
            ["FirmaEposta"] = "Firma e-posta",
            ["HaftaSonuCalisma"] = "Hafta sonu çalışma (E/H)",
            ["FirmaWeb"] = "Firma web adresi",
            ["CalisanSayisi"] = "Çalışan sayısı",
            ["MuhendisSayisi"] = "Mühendis sayısı",
            ["UcretAliyor"] = "Ücret alıyor mu (E/H)",
            ["FirmaAdres"] = "Firma adresi",
            ["IsverenAdSoyad"] = "İşveren adı soyadı",
            ["IsverenUnvan"] = "İşveren görev / unvanı",
            ["IsverenEposta"] = "İşveren e-posta",
            ["IsverenTelefon"] = "İşveren telefon no",
            ["KaseImza"] = "İmza / kaşe",
            ["OgrenciOnayi"] = "Öğrenci onayı",
            ["DanismanOnayi"] = "Staj danışmanı onayı"
        };

        public static string AlanAdi(string anahtar) => AlanAdlari.TryGetValue(anahtar, out var ad) ? ad : anahtar;

        public static void Aktar(AnalizSonucu analiz, Ek16Belgesi belge)
        {
            // Raporda görünen ad; OCR'ın okuyup biçime uymadığı için kabul etmediği metin varsa o da yazılır
            var okunamayan = new List<string>(analiz.OkunamayanAlanlar.Select(a =>
                analiz.BicimeUymayanlar.TryGetValue(a, out var ham)
                    ? $"{AlanAdi(a)} (okunan \"{ham}\" beklenen biçimde değil)"
                    : AlanAdi(a)));
            // Kurallar okunamayan alanları anahtarla tanır (hata saymaz, elle kontrol ister)
            belge.OkunamayanAnahtarlar = new HashSet<string>(analiz.OkunamayanAlanlar);
            belge.OkumaKaynagi = analiz.Kaynak; // 4.3: OCR ile okunan belgede küçük farklar uyarı olur
            // Biçime uymayan TC (yalnızca OCR yolu) 4.3'te veri tabanıyla karşılaştırılmak üzere saklanır
            belge.OcrHamTc = belge.GoruntudenOkunduMu && analiz.BicimeUymayanlar.TryGetValue("TcKimlikUyruk", out var hamTc)
                ? hamTc.Trim() : string.Empty;
            belge.TcEslesmeNotu = string.Empty;
            var alanlar = analiz.OkunanAlanlar;
            string Metin(string anahtar) => alanlar.TryGetValue(anahtar, out var d) ? d.Trim() : string.Empty;

            // --- Öğrenci ---
            (belge.TcKimlikNo, belge.Uyruk) = IkiyeAyir(Metin("TcKimlikUyruk"));
            belge.TcKimlikNo = belge.TcKimlikNo.Replace(" ", "");
            belge.AdSoyad = Metin("AdSoyad");
            belge.DogumTarihi = TarihOku(Metin("DogumTarihi"), "DogumTarihi", okunamayan, belge.OkunamayanAnahtarlar);
            belge.OgrenciNo = Metin("OgrenciNo").Replace(" ", "");
            belge.OncekiStajGunu = SayiOku(Metin("OncekiStajGunu"), "OncekiStajGunu", okunamayan, belge.OkunamayanAnahtarlar);
            belge.OgretimYili = Metin("OgretimYili");
            belge.OgrenciAdresi = Metin("IkametgahAdresi");

            // "ad@alan.com / +90 555 ..." : '@' içeren parça e-posta, diğeri telefon
            var (birinci, ikinci) = IkiyeAyir(Metin("EpostaTelefon"));
            if (birinci.Contains('@') || ikinci.Length == 0 && !birinci.Any(char.IsDigit))
            {
                belge.OgrenciEposta = birinci;
                belge.OgrenciTelefonu = ikinci;
            }
            else
            {
                belge.OgrenciEposta = ikinci;
                belge.OgrenciTelefonu = birinci;
            }

            // Sağlık yardım statüsü: tek kutu işaretliyse numarası, hiç yoksa null, birden fazlaysa 0
            var saglik = analiz.IsaretliKutular
                .Where(k => k.StartsWith("SaglikYardimStatusu.", StringComparison.Ordinal))
                .Select(k => int.TryParse(k["SaglikYardimStatusu.".Length..], out int n) ? n : 0)
                .Where(n => n > 0)
                .ToList();
            belge.SaglikYardimStatusu = saglik.Count switch { 0 => null, 1 => saglik[0], _ => 0 };

            // --- Staj yapılan yer ---
            belge.FirmaAdi = Metin("FirmaAdi");
            belge.FirmaHizmetAlani = Metin("HizmetAlani");
            belge.FirmaTelefonu = Metin("FirmaTelefon");
            belge.FirmaFaksNo = Metin("FirmaFaks");
            belge.FirmaEposta = Metin("FirmaEposta");
            belge.FirmaWebAdresi = Metin("FirmaWeb");
            belge.FirmaAdresi = Metin("FirmaAdres");
            belge.YurtdisiStajiMi = EvetHayirOku(Metin("YurtdisiStaji"), "YurtdisiStaji", okunamayan, belge.OkunamayanAnahtarlar);
            belge.HaftaSonuCalisiliyorMu = EvetHayirOku(Metin("HaftaSonuCalisma"), "HaftaSonuCalisma", okunamayan, belge.OkunamayanAnahtarlar);
            belge.UcretAliyorMu = EvetHayirOku(Metin("UcretAliyor"), "UcretAliyor", okunamayan, belge.OkunamayanAnahtarlar);
            belge.CalisanSayisi = SayiOku(Metin("CalisanSayisi"), "CalisanSayisi", okunamayan, belge.OkunamayanAnahtarlar);
            belge.IsyerindekiMuhendisSayisi = SayiOku(Metin("MuhendisSayisi"), "MuhendisSayisi", okunamayan, belge.OkunamayanAnahtarlar);

            belge.BaslangicTarihi = TarihOku(Metin("StajBaslamaTarihi"), "StajBaslamaTarihi", okunamayan, belge.OkunamayanAnahtarlar) ?? default;
            belge.BitisTarihi = TarihOku(Metin("StajBitisTarihi"), "StajBitisTarihi", okunamayan, belge.OkunamayanAnahtarlar) ?? default;
            belge.ToplamIsGunu = SayiOku(Metin("StajGunSayisi"), "StajGunSayisi", okunamayan, belge.OkunamayanAnahtarlar) ?? 0;

            // --- İşveren ---
            belge.IsverenAdSoyad = Metin("IsverenAdSoyad");
            belge.IsverenUnvani = Metin("IsverenUnvan");
            belge.IsverenEposta = Metin("IsverenEposta");
            belge.IsverenTelefonu = Metin("IsverenTelefon");

            // --- Onay kısımları (belirlenemezse güvenli taraf: kaşe yok, onaylar boş kabul edilir;
            //     alan zaten okunamayanlar listesinde raporlanır) ---
            belge.KaseVeImzaVarMi = analiz.ImzaKase.KaseImzaVar ?? false;
            belge.OgrenciOnayVarMi = analiz.ImzaKase.OgrenciOnayiDolu ?? false;
            belge.DanismanOnayVarMi = analiz.ImzaKase.DanismanOnayiDolu ?? false;

            belge.BosAlanlar = analiz.BosAlanlar.Select(AlanAdi).ToList();
            belge.OkunamayanAlanlar = okunamayan.Distinct().ToList();
        }

        // "a / b" → ("a", "b"); '/' yoksa ("a", "")
        private static (string, string) IkiyeAyir(string metin)
        {
            int i = metin.IndexOf('/');
            return i < 0 ? (metin.Trim(), string.Empty) : (metin[..i].Trim(), metin[(i + 1)..].Trim());
        }

        private static DateTime? TarihOku(string metin, string anahtar, List<string> okunamayan, HashSet<string>? okunamayanAnahtarlar)
        {
            if (metin.Length == 0) return null;
            if (DateTime.TryParseExact(metin, TarihBicimleri, CultureInfo.InvariantCulture, DateTimeStyles.None, out var tarih))
                return tarih;
            okunamayan.Add($"{AlanAdi(anahtar)} (\"{metin}\" tarih olarak okunamadı)");
            okunamayanAnahtarlar?.Add(anahtar);
            return null;
        }

        private static int? SayiOku(string metin, string anahtar, List<string> okunamayan, HashSet<string>? okunamayanAnahtarlar)
        {
            if (metin.Length == 0) return null;
            if (int.TryParse(metin.Replace(" ", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out int sayi))
                return sayi;
            okunamayan.Add($"{AlanAdi(anahtar)} (\"{metin}\" sayı olarak okunamadı)");
            okunamayanAnahtarlar?.Add(anahtar);
            return null;
        }

        private static bool? EvetHayirOku(string metin, string anahtar, List<string> okunamayan, HashSet<string>? okunamayanAnahtarlar)
        {
            if (metin.Length == 0) return null;
            switch (metin.Trim().ToUpper(new CultureInfo("tr-TR")))
            {
                case "E": case "EVET": return true;
                case "H": case "HAYIR": return false;
            }
            okunamayan.Add($"{AlanAdi(anahtar)} (\"{metin}\" E/H değil)");
            okunamayanAnahtarlar?.Add(anahtar);
            return null;
        }
    }
}
