using System.Text.RegularExpressions;

namespace GorselIslemeApi.Ortak
{
    // Birleşik kesit görüntüsünün OCR metnini alanlara ayırır. Görüntüde her kesitin solunda
    // "07:" gibi bir numara vardır; numarayla başlayan satır o alanın değeridir, numarasız
    // sonraki satırlar (çok satırlı hücreler: adres, "TC / uyruk", "e-posta / telefon") aynı alana eklenir.
    // Numarası cevapta hiç geçmeyen alan sözlükte yer almaz (çağıran "okunamadı" sayar).
    public static class NumaraliMetinCozucu
    {
        // OCR "0" yerine "O" okuyabilir; ayraç ':' ya da ';' olmalı ('.' tarihlerle karışır)
        private static readonly Regex NumaraDeseni = new(@"^\s*([0-9Oo]{1,2})\s*[:;]\s*(.*)$");

        public static Dictionary<int, string> Coz(string ocrMetni, ISet<int> beklenenNumaralar)
        {
            var sonuc = new Dictionary<int, string>();
            int? gecerli = null;

            foreach (string hamSatir in ocrMetni.Replace("\r", "").Split('\n'))
            {
                string satir = hamSatir.Trim();
                if (satir.Length == 0) continue;

                var e = NumaraDeseni.Match(satir);
                if (e.Success && int.TryParse(e.Groups[1].Value.Replace('O', '0').Replace('o', '0'), out int no)
                    && beklenenNumaralar.Contains(no) && !sonuc.ContainsKey(no))
                {
                    gecerli = no;
                    sonuc[no] = e.Groups[2].Value.Trim();
                }
                else if (gecerli != null)
                {
                    sonuc[gecerli.Value] = (sonuc[gecerli.Value] + "\n" + satir).Trim();
                }
                // ilk numaradan önceki satırlar hiçbir alana ait değildir, atılır
            }
            return sonuc;
        }
    }
}
