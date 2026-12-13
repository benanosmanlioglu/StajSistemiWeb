using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace StajSistemi.Dogrulama
{
    // Resmi ve dini bayram listesi koda gömülü değildir; tatiller.json ayar dosyasından okunur.
    // Arife günleri yarım gün olduğu için listeye alınmaz (iş günü sayılır).
    public class TatilTakvimi
    {
        public IReadOnlyCollection<DateTime> Tarihler { get; }

        public TatilTakvimi(IEnumerable<DateTime> tarihler)
        {
            Tarihler = new HashSet<DateTime>(tarihler);
        }

        // "ResmiTatiller" bölümündeki her kaydın "Tarih" alanı (yyyy-MM-dd) okunur
        public static TatilTakvimi AyarlardanOku(IConfiguration ayarlar)
        {
            var tarihler = new List<DateTime>();

            foreach (var kayit in ayarlar.GetSection("ResmiTatiller").GetChildren())
            {
                string? metin = kayit["Tarih"];
                if (DateTime.TryParseExact(metin, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                           DateTimeStyles.None, out DateTime tarih))
                {
                    tarihler.Add(tarih.Date);
                }
                else
                {
                    throw new FormatException($"tatiller.json içinde geçersiz tarih: \"{metin}\"");
                }
            }

            return new TatilTakvimi(tarihler);
        }
    }
}
