using System.Globalization;
using System.Text;

namespace GorselIslemeApi.Ortak
{
    public static class MetinYardimcisi
    {
        private static readonly CultureInfo TurkceKultur = new("tr-TR");

        // Etiket karşılaştırması için: Türkçe büyük harfe çevirir, Türkçe harfleri ASCII karşılığına
        // indirir, harf ve rakam dışındaki her şeyi atar. "T.C. KİMLİK NO/ UYRUĞU" → "TCKIMLIKNOUYRUGU"
        public static string Sadelestir(string? metin)
        {
            if (string.IsNullOrEmpty(metin)) return string.Empty;

            var sb = new StringBuilder(metin.Length);
            foreach (char c in metin.ToUpper(TurkceKultur))
            {
                char d = c switch
                {
                    'İ' or 'I' or 'Î' => 'I',
                    'Ş' => 'S',
                    'Ğ' => 'G',
                    'Ü' or 'Û' => 'U',
                    'Ö' => 'O',
                    'Ç' => 'C',
                    'Â' => 'A',
                    _ => c
                };
                if (char.IsAsciiLetterOrDigit(d)) sb.Append(d);
            }
            return sb.ToString();
        }

        // Hücre metni etiketle başlıyor mu? OCR hatalarına karşı uzun etiketlerde
        // birkaç harflik farka izin verilir; kısa etiketlerde (ör. "Adı") birebir eşleşme aranır.
        public static bool EtiketleBasliyor(string sadeHucre, string sadeEtiket)
        {
            if (sadeEtiket.Length == 0 || sadeHucre.Length < sadeEtiket.Length) return false;
            if (sadeHucre.StartsWith(sadeEtiket, StringComparison.Ordinal)) return true;
            if (sadeEtiket.Length < 8) return false;

            int izinVerilen = Math.Max(1, sadeEtiket.Length / 8);
            return Uzaklik(sadeHucre[..sadeEtiket.Length], sadeEtiket) <= izinVerilen;
        }

        // Levenshtein uzaklığı
        public static int Uzaklik(string a, string b)
        {
            var onceki = new int[b.Length + 1];
            var simdiki = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) onceki[j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                simdiki[0] = i;
                for (int j = 1; j <= b.Length; j++)
                {
                    int maliyet = a[i - 1] == b[j - 1] ? 0 : 1;
                    simdiki[j] = Math.Min(Math.Min(simdiki[j - 1] + 1, onceki[j] + 1), onceki[j - 1] + maliyet);
                }
                (onceki, simdiki) = (simdiki, onceki);
            }
            return onceki[b.Length];
        }

        // Onay kısımlarında basılı şablon metni çıkarıldıktan sonra geriye bir şey kalıyor mu?
        public static bool SablonDisiMetinVar(string hucreMetni, string sablonMetni)
        {
            var sablonKelimeleri = new HashSet<string>(
                sablonMetni.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                           .Select(Sadelestir)
                           .Where(k => k.Length > 0));

            return hucreMetni.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                             .Select(Sadelestir)
                             .Where(k => k.Length > 0)
                             .Any(k => !sablonKelimeleri.Contains(k));
        }

        public static bool SablonKelimesiMi(string kelime, string sablonMetni)
        {
            string sade = Sadelestir(kelime);
            if (sade.Length == 0) return true; // noktalama vb.
            return sablonMetni.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                              .Any(s => Sadelestir(s) == sade);
        }
    }
}
