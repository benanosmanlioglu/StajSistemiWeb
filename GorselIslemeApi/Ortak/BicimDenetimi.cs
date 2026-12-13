using System.Globalization;
using System.Text.RegularExpressions;

namespace GorselIslemeApi.Ortak
{
    // OCR güven kuralı: OCR'ın döndürdüğü değer alanın beklenen biçimine uymuyorsa yanlış okunmuş
    // kabul edilir ve alan "okunamadı" olur. Uyuyorsa değer sade biçimiyle döner.
    // Yalnızca OCR yolunda kullanılır; Word belgesindeki değer olduğu gibi alınır (biçim hatası
    // orada öğrencinin hatasıdır ve web sitesindeki kurallar raporlar).
    public static class BicimDenetimi
    {
        private static readonly CultureInfo TurkceKultur = new("tr-TR");

        private static readonly Regex EpostaDeseni = new(@"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(\.[A-Za-z0-9\-]+)*\.[A-Za-z]{2,}$");
        private static readonly Regex EpostaArama = new(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(\.[A-Za-z0-9\-]+)*\.[A-Za-z]{2,}");
        private static readonly Regex TarihDeseni = new(@"^(\d{1,2})\s*[./\-]\s*(\d{1,2})\s*[./\-]\s*(\d{4})$");
        private static readonly Regex OgretimYiliDeseni = new(@"^(\d{4})\s*[-–/]\s*(\d{4})(?:\s+(\S+))?$");
        private static readonly Regex WebDeseni = new(@"^(https?://)?[A-Za-z0-9\-]+(\.[A-Za-z0-9\-]+)+(/\S*)?$");
        private static readonly Regex TelefonKarakterleri = new(@"^[+\d\s().\-]+$");

        // Uyarsa sade değer, uymazsa null
        public static string? Denetle(string bicim, string metin)
        {
            string m = Sadelestir(metin);
            if (m.Length == 0) return null;

            return bicim switch
            {
                "Tarih" => Tarih(m),
                "Sayi" => Sayi(m),
                "Rakam" => Rakam(m),
                "Telefon" => Telefon(m),
                "Eposta" => Eposta(m),
                "EpostaTelefon" => EpostaTelefon(m),
                "TcUyruk" => TcUyruk(m),
                "EvetHayir" => EvetHayir(m),
                "OgretimYili" => OgretimYili(m),
                "Web" => Web(m),
                "AdSoyad" => AdSoyad(m),
                "OgrenciNo" => OgrenciNo(m),
                _ => Metin(m)
            };
        }

        // Satır sonları boşluğa çevrilir; hücre çizgisi kalıntısı '|' karakterleri atılır
        public static string Sadelestir(string? metin) =>
            string.Join(' ', (metin ?? string.Empty).Replace('|', ' ')
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        // gg.aa.yyyy, gerçek bir tarih olmalı
        private static string? Tarih(string m)
        {
            var e = TarihDeseni.Match(m);
            if (!e.Success) return null;
            int gun = int.Parse(e.Groups[1].Value), ay = int.Parse(e.Groups[2].Value), yil = int.Parse(e.Groups[3].Value);
            if (yil < 1900 || yil > 2100 || ay < 1 || ay > 12 || gun < 1 || gun > DateTime.DaysInMonth(yil, ay)) return null;
            return new DateTime(yil, ay, gun).ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        }

        // Yalnızca rakamlardan oluşan sayı (boşluk olmadan), en fazla 6 basamak
        private static string? Sayi(string m) =>
            m.Length <= 6 && m.All(char.IsAsciiDigit) ? int.Parse(m, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture) : null;

        // Rakam dizisi (öğrenci numarası gibi); aradaki boşluklar atılır
        private static string? Rakam(string m)
        {
            string r = m.Replace(" ", "");
            return r.Length >= 5 && r.All(char.IsAsciiDigit) ? r : null;
        }

        // Yalnızca telefon karakterleri; rakamlar 10 hane, 0 + 10 hane ya da 90 + 10 hane olmalı
        private static string? Telefon(string m)
        {
            if (!TelefonKarakterleri.IsMatch(m)) return null;
            string rakamlar = new(m.Where(char.IsAsciiDigit).ToArray());
            bool uygun = rakamlar.Length == 10
                      || rakamlar.Length == 11 && rakamlar[0] == '0'
                      || rakamlar.Length == 12 && rakamlar.StartsWith("90", StringComparison.Ordinal);
            return uygun ? m : null;
        }

        private static string? Eposta(string m)
        {
            string e = m.Replace(" ", "");
            return EpostaDeseni.IsMatch(e) ? e : null;
        }

        // "ad@alan.com / +90 555 ..." : iki parça da kendi biçimine uymalı.
        // OCR '/' işaretini kaçırabilir; e-posta metin içinde aranır, kalan kısım telefon sayılır.
        private static string? EpostaTelefon(string m)
        {
            var e = EpostaArama.Match(m);
            if (!e.Success) return null;
            string kalan = (m[..e.Index] + " " + m[(e.Index + e.Length)..]).Replace('/', ' ');
            string? telefon = Telefon(Sadelestir(kalan));
            return telefon == null ? null : $"{e.Value} / {telefon}";
        }

        // "10000000146 / T.C" : 11 haneli, 0 ile başlamayan TC kimlik no; uyruk kısmı olduğu gibi alınır
        private static string? TcUyruk(string m)
        {
            int bolu = m.IndexOf('/');
            string tc = (bolu < 0 ? m.Split(' ')[0] : m[..bolu]).Replace(" ", "");
            string uyruk = bolu < 0 ? Sadelestir(m[(m.Split(' ')[0].Length)..]) : Sadelestir(m[(bolu + 1)..]);
            if (tc.Length != 11 || !tc.All(char.IsAsciiDigit) || tc[0] == '0') return null;
            return uyruk.Length == 0 ? tc : $"{tc} / {uyruk}";
        }

        private static string? EvetHayir(string m) => m.ToUpper(TurkceKultur) switch
        {
            "E" or "EVET" => "E",
            "H" or "HAYIR" => "H",
            _ => null
        };

        // "2026-2027" ya da "2026-2027 Bahar" (dönem varsa Güz / Bahar / Yaz olmalı)
        private static string? OgretimYili(string m)
        {
            var e = OgretimYiliDeseni.Match(m);
            if (!e.Success) return null;
            string donem = e.Groups[3].Value;
            if (donem.Length > 0)
            {
                string d = MetinYardimcisi.Sadelestir(donem);
                if (d != "GUZ" && d != "BAHAR" && d != "YAZ") return null;
            }
            return $"{e.Groups[1].Value}-{e.Groups[2].Value}" + (donem.Length > 0 ? " " + donem : "");
        }

        private static string? Web(string m)
        {
            string w = m.Replace(" ", "");
            return WebDeseni.IsMatch(w) ? w : null;
        }

        // Serbest metin (adres, unvan, firma adı): en az 2 harf; bütün karakterler Latin alfabesi ve
        // olağan noktalama işaretleri olmalı (OCR'ın Kiril/Asya karakteri ya da sembol sandığı bozuk
        // okumalar elenir); metnin çoğu harf olmalı
        private static string? Metin(string m)
        {
            int harf = m.Count(char.IsLetter);
            if (harf < 2) return null;
            if (m.Any(c => c > LatinSonu && !IzinliIsaretler.Contains(c))) return null;
            int gorunen = m.Count(c => !char.IsWhiteSpace(c));
            return harf * 2 >= gorunen ? m : null;
        }

        // Latin Genişletilmiş-B bloğunun sonu (U+024F); Türkçe harfler bunun içindedir
        private const char LatinSonu = 'ɏ';
        private const string IzinliIsaretler = "–—‘’“”"; // – — ‘ ’ “ ”

        // Ad soyad: en az iki kelime; her kelime en az 2 harf ve yalnızca harf (' - . olabilir)
        private static string? AdSoyad(string m)
        {
            if (Metin(m) == null) return null;
            var kelimeler = m.Split(' ');
            bool uygun = kelimeler.Length >= 2 && kelimeler.All(k =>
                k.Count(char.IsLetter) >= 2 && k.All(c => char.IsLetter(c) || c == '\'' || c == '-' || c == '.'));
            return uygun ? m : null;
        }

        // Öğrenci numarası: 9 haneli rakam (Kocaeli Üniversitesi biçimi, ör. 220101001)
        private static string? OgrenciNo(string m)
        {
            string r = m.Replace(" ", "");
            return r.Length == 9 && r.All(char.IsAsciiDigit) ? r : null;
        }
    }
}
