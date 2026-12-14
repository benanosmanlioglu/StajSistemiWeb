using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace StajSistemi.Dogrulama.Kurallar
{
    // Ayrıştırılmış adres. Bulunamayan parça null kalır.
    public class AdresParcalari
    {
        public string? Mahalle { get; set; }  // "Kozluk" (Mah./Mahallesi olmadan)
        public string? Yol { get; set; }      // "Hürriyet Cad." (tür kısaltılmış: Cad./Sok./Bul.)
        public string? KapiNo { get; set; }   // "15", "15/2"
        public string? Daire { get; set; }    // "4"
        public string? Ilce { get; set; }     // "İzmit"
        public string? Il { get; set; }       // "Kocaeli"

        // Eksik parçaların rapordaki adları; boşsa adres tamdır
        public List<string> Eksikler { get; } = new();

        public bool TamMi => Eksikler.Count == 0;

        // Virgül, boşluk ve büyük/küçük harf farkından bağımsız tek biçim:
        // "KOZLUK MAH., HÜRRİYET CAD., NO:15, D:4, İZMİT/KOCAELİ"
        public string Normal(CultureInfo kultur) =>
            $"{Mahalle} Mah., {Yol}, No:{KapiNo}, D:{Daire}, {Ilce}/{Il}".ToUpper(kultur);
    }

    // İkametgâh adresini virgüle göre değil anahtar kelimelere göre parçalar:
    // Mah./Mahallesi, Cad./Caddesi/Sok./Sokak/Bulvar, No:, D:/Daire, İlçe/İl.
    // Virgüllü ve virgülsüz yazım, "No:15" ve "No: 15" aynı kabul edilir. Parçaların sırası aranmaz.
    // İlçe/İl eğik çizgisiz yazılmışsa ("D:4 İzmit Kocaeli") Daire'den sonra kalan son iki kelime ilçe ve il sayılır.
    public static class AdresAyristirici
    {
        private static readonly CultureInfo TurkceKultur = new("tr-TR");

        // Desenler küçük harfle yazıldı; adres önce Türkçe kurallarla küçültülür ("MAHALLESİ" → "mahallesi").
        // Adres harf sayısı değişmeden küçültüldüğü için eşleşme konumları özgün metinde de geçerlidir.
        private static readonly Regex MahalleDeseni = new(@"(?<![\p{L}\d])(mahallesi|mah)(?![\p{L}])\.?");
        private static readonly Regex YolDeseni = new(
            @"(?<![\p{L}\d])(?<tur>caddesi|cad|sokağı|sokak|sok|bulvarı|bulvar|bulv|blv|bul)(?![\p{L}])\.?");
        private static readonly Regex KapiNoDeseni = new(@"(?<![\p{L}\d])no\s*[:.]?\s*(?<no>\d+(?:/\d+)?[\p{L}]?)(?![\d])");
        private static readonly Regex DaireDeseni = new(@"(?<![\p{L}\d])(daire|d)\s*[:.]?\s*(?<no>\d+)(?![\d])");
        private static readonly Regex IlceIlDeseni = new(
            @"(?<ilce>\p{L}+(?:[ \t]+\p{L}+)*)\s*/\s*(?<il>\p{L}+(?:[ \t]+\p{L}+)*)");

        public static AdresParcalari Ayristir(string? adres)
        {
            var sonuc = new AdresParcalari();
            string metin = Regex.Replace(adres ?? string.Empty, @"\s+", " ").Trim();
            string kucuk = metin.ToLower(TurkceKultur);
            if (kucuk.Length != metin.Length) kucuk = metin.ToLowerInvariant(); // konumlar kaymasın

            // Bulunan parçaların konumları; mahalle ve yol adları, kendinden önceki parçanın bitişinden
            // anahtar kelimeye kadar olan metindir
            var bitisler = new List<int>();
            Match mah = MahalleDeseni.Match(kucuk);
            Match yol = YolDeseni.Match(kucuk);
            Match no = KapiNoDeseni.Match(kucuk);
            Match daire = DaireDeseni.Match(kucuk);
            Match ilceIl = IlceIlDeseni.Match(kucuk, no.Success ? no.Index + no.Length : 0);
            if (!ilceIl.Success) ilceIl = IlceIlDeseni.Match(kucuk);
            foreach (var m in new[] { mah, yol, no, daire, ilceIl })
                if (m.Success) bitisler.Add(m.Index + m.Length);

            string OncekiMetin(Match m)
            {
                int bas = bitisler.Where(b => b <= m.Index).DefaultIfEmpty(0).Max();
                return metin[bas..m.Index].Trim(' ', ',', ';').Trim();
            }

            if (mah.Success && OncekiMetin(mah).Length > 0) sonuc.Mahalle = OncekiMetin(mah);
            else sonuc.Eksikler.Add("mahalle (\"Mah.\" / \"Mahallesi\")");

            if (yol.Success && OncekiMetin(yol).Length > 0)
                sonuc.Yol = $"{OncekiMetin(yol)} {YolTuru(yol.Groups["tur"].Value)}";
            else sonuc.Eksikler.Add("cadde / sokak / bulvar (\"Cad.\", \"Sok.\", \"Bulvar\")");

            if (no.Success) sonuc.KapiNo = metin.Substring(no.Groups["no"].Index, no.Groups["no"].Length);
            else sonuc.Eksikler.Add("kapı numarası (\"No:\")");

            if (daire.Success) sonuc.Daire = daire.Groups["no"].Value;
            else sonuc.Eksikler.Add("daire (\"D:\" / \"Daire\")");

            if (ilceIl.Success)
            {
                sonuc.Ilce = metin.Substring(ilceIl.Groups["ilce"].Index, ilceIl.Groups["ilce"].Length);
                sonuc.Il = metin.Substring(ilceIl.Groups["il"].Index, ilceIl.Groups["il"].Length);
            }
            else if (EgikCizgisizIlceIl(metin, daire, bitisler) is (string ilce, string il))
            {
                sonuc.Ilce = ilce;
                sonuc.Il = il;
            }
            else sonuc.Eksikler.Add("ilçe / il (\"İlçe/İl\")");

            return sonuc;
        }

        // "İzmit Kocaeli" gibi eğik çizgisiz yazım: Daire parçası bulunduysa, bulunan son parçadan sonra kalan
        // metnin son iki kelimesi ilçe ve il kabul edilir. Tek kelime kalırsa ilçe/il eksik sayılır.
        private static (string Ilce, string Il)? EgikCizgisizIlceIl(string metin, Match daire, List<int> bitisler)
        {
            if (!daire.Success) return null;
            var kelimeler = Regex.Matches(metin[bitisler.Max()..], @"\p{L}+");
            if (kelimeler.Count < 2) return null;
            return (kelimeler[^2].Value, kelimeler[^1].Value);
        }

        private static string YolTuru(string tur) => tur switch
        {
            "caddesi" or "cad" => "Cad.",
            "sokağı" or "sokak" or "sok" => "Sok.",
            _ => "Bul."
        };
    }
}
