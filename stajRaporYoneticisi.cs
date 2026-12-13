using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

    // Sistemde biriken Ek-16 belgelerini analiz eden, statü dağılımını hesaplayan
    // ve komisyon için hata analizi raporları üreten servis sınıfıdır.
    // Hesaplama metotları sonucu döndürür (admin panelindeki Rapor sekmesi kullanır);
    // ...Yazdir / ...Raporla metotları aynı sonucu konsola yazar.

namespace StajSistemi.Modeller
{
    // Rapor sekmesindeki bir satır: statü ve o statüdeki belge sayısı
    public record StatuSayisi(BelgeStatusu Durum, int Sayi);

    // En sık hatalardan biri: hangi kuralda, hangi alan; kaç belgede görüldüğü
    public record HataSayisi(string Kural, string Hata, int BelgeSayisi);

    public class StajRaporYoneticisi
    {
        // HataKayitlari satırı "[Kural adı] mesaj" biçimindedir
        private static readonly Regex KayitDeseni = new(@"^\[(?<kural>[^\]]+)\]\s*(?<mesaj>.*)$", RegexOptions.Singleline);

        // Her statüdeki belge sayısı (sayısı sıfır olan statüler de listede yer alır)
        public List<StatuSayisi> StatuDagilimi(List<Ek16Belgesi> belgeler)
        {
            return Enum.GetValues<BelgeStatusu>()
                .Select(d => new StatuSayisi(d, belgeler.Count(b => b.Durum == d)))
                .ToList();
        }

        // Tamamlanan belgelerin bütün belgelere oranı (%)
        public double BasariOrani(List<Ek16Belgesi> belgeler) =>
            belgeler.Count == 0 ? 0 : 100.0 * belgeler.Count(b => b.Durum == BelgeStatusu.Tamamlandi) / belgeler.Count;

        // Hatalar kural + alan bazında gruplanır: "Doğum tarihi: belgede 15.05.2005, kayıtta ..." gibi
        // satırlarda değerler belgeden belgeye değiştiği için yalnızca ':' öncesindeki alan adı kullanılır.
        // Aynı hata bir belgede birden çok kez geçse de bir sayılır.
        public List<HataSayisi> EnSikHatalar(List<Ek16Belgesi> belgeler, int adet = 10)
        {
            return belgeler
                .SelectMany(b => b.HataKayitlari.SelectMany(HatayiParcala).Distinct().Select(h => (b.Id, h.Kural, h.Hata)))
                .GroupBy(x => (x.Kural, x.Hata))
                .Select(g => new HataSayisi(g.Key.Kural, g.Key.Hata, g.Select(x => x.Id).Distinct().Count()))
                .OrderByDescending(h => h.BelgeSayisi)
                .ThenBy(h => h.Kural)
                .Take(adet)
                .ToList();
        }

        private static IEnumerable<(string Kural, string Hata)> HatayiParcala(string kayit)
        {
            var e = KayitDeseni.Match(kayit.Trim());
            string kural = e.Success ? e.Groups["kural"].Value : "Diğer";
            string mesaj = e.Success ? e.Groups["mesaj"].Value : kayit;

            foreach (string hamSatir in mesaj.Split('\n'))
            {
                string satir = hamSatir.Trim().TrimStart('•').Trim();
                if (satir.Length == 0) continue;

                int iki = satir.IndexOf(':');
                yield return (kural, iki > 0 && iki <= 60 ? satir[..iki].Trim() : satir);
            }
        }

        public void GenelDurumRaporuYazdir(List<Ek16Belgesi> belgeler)
        {
            if (belgeler == null || belgeler.Count == 0)
            {
                Console.WriteLine("Raporda gösterilecek belge bulunamadı.");
                return;
            }

            Console.WriteLine("========================================");
            Console.WriteLine("       STAJ SİSTEMİ GENEL RAPORU        ");
            Console.WriteLine("========================================");
            Console.WriteLine($"Toplam Yüklenen Belge : {belgeler.Count}");
            foreach (var s in StatuDagilimi(belgeler))
                Console.WriteLine($"{s.Durum.Metin(),-22}: {s.Sayi}");
            Console.WriteLine("----------------------------------------");
            Console.WriteLine($"Süreç Başarı Oranı    : %{BasariOrani(belgeler):F1}");
            Console.WriteLine("========================================\n");
        }

        public void EnSikHatalariRaporla(List<Ek16Belgesi> belgeler)
        {
            if (belgeler == null || belgeler.Count == 0) return;

            var hatalar = EnSikHatalar(belgeler, int.MaxValue);
            if (hatalar.Count == 0)
            {
                Console.WriteLine("Sistemde kayıtlı herhangi bir belge hatası bulunmuyor. Her şey yolunda!");
                return;
            }

            Console.WriteLine("========================================");
            Console.WriteLine("        EN ÇOK YAPILAN HATALAR          ");
            Console.WriteLine("========================================");
            int sira = 1;
            foreach (var h in hatalar)
                Console.WriteLine($"{sira++}. [{h.BelgeSayisi} Belgede] -> [{h.Kural}] {h.Hata}");
            Console.WriteLine("========================================\n");
        }

        public List<Ek16Belgesi> TamamlananBelgeleriGetir(List<Ek16Belgesi> belgeler)
        {
            if (belgeler == null) return new List<Ek16Belgesi>();
            return belgeler.Where(b => b.Durum == BelgeStatusu.Tamamlandi && b.KilitliMi).ToList();
        }
    }
}
