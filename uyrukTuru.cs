namespace StajSistemi.Modeller
{
    // Uyruk değerlerinin sistemdeki tek tanımı.
    public enum UyrukTuru { TC, Yabanci }

    public static class UyrukCevirici
    {
        // "TC", "T.C.", "tc", "Yabancı", "Yabanci", "YABANCI" → hepsini tanır.
        // ToUpperInvariant 'ı' ve 'İ' harflerini değiştirmez; bu yüzden büyütmeden önce
        // 'ı'→'i', 'İ'→'I' yapılır, böylece "Yabancı" da "YABANCI" olur.
        // Tanınmayan değerde false döner; sessizce TC kabul edilmez.
        public static bool TryCevir(string? metin, out UyrukTuru uyruk)
        {
            string m = (metin ?? "").Trim()
                                    .Replace('ı', 'i')
                                    .Replace('İ', 'I')
                                    .ToUpperInvariant()
                                    .Replace(".", "");

            switch (m)
            {
                case "TC":      uyruk = UyrukTuru.TC;      return true;
                case "YABANCI": uyruk = UyrukTuru.Yabanci; return true;
                default:        uyruk = UyrukTuru.TC;      return false;
            }
        }
    }
}
