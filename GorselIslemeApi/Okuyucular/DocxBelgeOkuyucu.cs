using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using GorselIslemeApi.Modeller;
using GorselIslemeApi.Ortak;
using Microsoft.Extensions.Options;

namespace GorselIslemeApi.Okuyucular
{
    // Word (.docx) belgesini doğrudan XML yapısından okur; görüntü işleme gerekmez.
    //  - Alanlar: tablolarda etiketin yanındaki hücre
    //  - Sağlık kutuları: Word içerik denetimi (w14:checkbox / w14:checked)
    //  - Kaşe: "İmza / Kaşe" hücresinde (dikey birleşik hücrenin tamamında) resim var mı
    //  - Onaylar: basılı şablon metni dışında yazı veya resim var mı
    public class DocxBelgeOkuyucu : IBelgeOkuyucu
    {
        private const string W14 = "http://schemas.microsoft.com/office/word/2010/wordml";

        private readonly SablonAyarlari _sablon;

        public DocxBelgeOkuyucu(IOptions<SablonAyarlari> sablon)
        {
            _sablon = sablon.Value;
        }

        public IReadOnlyCollection<string> Uzantilar => new[] { ".docx" };

        public Task<AnalizSonucu> OkuAsync(byte[] icerik, CancellationToken iptal)
        {
            var sonuc = new AnalizSonucu { Kaynak = "docx" };

            WordprocessingDocument belge;
            try
            {
                belge = WordprocessingDocument.Open(new MemoryStream(icerik), false);
            }
            catch (Exception ex) when (ex is OpenXmlPackageException or InvalidDataException or FileFormatException)
            {
                sonuc.BelgeOkunabildi = false;
                sonuc.Hatalar.Add("Word belgesi açılamadı, dosya bozuk olabilir.");
                return Task.FromResult(sonuc);
            }

            using (belge)
            {
                var govde = belge.MainDocumentPart?.Document?.Body;
                var wordTablolari = govde?.Elements<Table>().ToList() ?? new List<Table>();

                if (wordTablolari.Count < _sablon.Tablolar.Count)
                    sonuc.Hatalar.Add($"Belgede resmi Ek-16'daki {_sablon.Tablolar.Count} tablo bulunamadı ({wordTablolari.Count} tablo var).");

                // 1) Etiket-değer alanları
                var tablolar = wordTablolari.Select(TabloyuOku).ToList();
                EtiketEslestirici.AlanlariCikar(tablolar, _sablon, sonuc);

                // 2) Sağlık yardım statüsü kutuları
                SaglikKutulariniOku(wordTablolari, sonuc);

                // 3) Kaşe / imza ve onay kısımları
                sonuc.ImzaKase.KaseImzaVar = KaseVarMi(wordTablolari);
                sonuc.ImzaKase.OgrenciOnayiDolu = OnayDoluMu(wordTablolari, _sablon.OgrenciOnayBolgesi);
                sonuc.ImzaKase.DanismanOnayiDolu = OnayDoluMu(wordTablolari, _sablon.DanismanOnayBolgesi);

                if (sonuc.ImzaKase.KaseImzaVar == null) sonuc.OkunamayanAlanlar.Add("KaseImza");
                if (sonuc.ImzaKase.OgrenciOnayiDolu == null) sonuc.OkunamayanAlanlar.Add("OgrenciOnayi");
                if (sonuc.ImzaKase.DanismanOnayiDolu == null) sonuc.OkunamayanAlanlar.Add("DanismanOnayi");
            }

            return Task.FromResult(sonuc);
        }

        private static OkunanTablo TabloyuOku(Table tablo) => new()
        {
            Satirlar = tablo.Elements<TableRow>()
                .Select(tr => tr.Elements<TableCell>()
                    .Select(tc => new OkunanHucre { Metin = HucreMetni(tc) })
                    .ToList())
                .ToList()
        };

        // Paragraflar ve sekmeler boşlukla ayrılır (ör. "...arz ederim" + "Tarih:" bitişik kalmasın)
        private static string HucreMetni(OpenXmlElement hucre)
        {
            var parcalar = new List<string>();
            foreach (var paragraf in hucre.Descendants<Paragraph>())
            {
                var sb = new System.Text.StringBuilder();
                foreach (var oge in paragraf.Descendants())
                {
                    if (oge is Text t) sb.Append(t.Text);
                    else if (oge is TabChar || oge is Break || oge is CarriageReturn) sb.Append(' ');
                }
                parcalar.Add(sb.ToString());
            }
            return EtiketEslestirici.BosluklariSadelestir(string.Join(" ", parcalar));
        }

        private void SaglikKutulariniOku(List<Table> tablolar, AnalizSonucu sonuc)
        {
            var ayar = _sablon.SaglikKutulari;
            var hucre = EtiketinYanindakiHucre(tablolar, ayar.Tablo, ayar.Anahtar);
            if (hucre == null)
            {
                sonuc.OkunamayanAlanlar.Add(ayar.Anahtar);
                return;
            }

            // Word içerik denetimi: <w14:checkbox><w14:checked w14:val="1"/>
            var durumlar = hucre.Descendants()
                .Where(e => e.LocalName == "checked" && e.NamespaceUri == W14)
                .Select(e => e.GetAttributes().Any(a => a.LocalName == "val" && (a.Value == "1" || a.Value == "true")))
                .ToList();

            // İçerik denetimi yoksa (ör. kutu karakterle yazılmışsa) ☒ / ☐ karakterlerine bakılır
            if (durumlar.Count == 0)
            {
                durumlar = HucreMetni(hucre)
                    .Where(c => c is '☐' or '☒' or '☑')
                    .Select(c => c != '☐')
                    .ToList();
            }

            if (durumlar.Count != ayar.KutuSayisi)
            {
                sonuc.OkunamayanAlanlar.Add(ayar.Anahtar);
                return;
            }

            for (int i = 0; i < durumlar.Count; i++)
                if (durumlar[i]) sonuc.IsaretliKutular.Add($"{ayar.Anahtar}.{i + 1}");
        }

        // Şablonda anahtarı verilen etiketin hemen sağındaki hücre
        private TableCell? EtiketinYanindakiHucre(List<Table> tablolar, int tabloNo, string anahtar)
        {
            if (tabloNo >= tablolar.Count) return null;
            var alan = _sablon.Tablolar[tabloNo].Alanlar.FirstOrDefault(a => a.Anahtar == anahtar);
            if (alan == null) return null;

            string sadeEtiket = MetinYardimcisi.Sadelestir(alan.Etiket);
            foreach (var satir in tablolar[tabloNo].Elements<TableRow>())
            {
                var hucreler = satir.Elements<TableCell>().ToList();
                for (int i = 0; i + 1 < hucreler.Count; i++)
                {
                    if (MetinYardimcisi.EtiketleBasliyor(MetinYardimcisi.Sadelestir(HucreMetni(hucreler[i])), sadeEtiket))
                        return hucreler[i + 1];
                }
            }
            return null;
        }

        // "İmza / Kaşe" hücresi dikeyde birleştirilmiştir (vMerge). Resim, birleşik hücrenin
        // alt satırlardaki devamında da olabilir; bu yüzden aynı ızgara sütunundaki devam hücrelerine de bakılır.
        private bool? KaseVarMi(List<Table> tablolar)
        {
            var ayar = _sablon.KaseBolgesi;
            if (ayar.Tablo >= tablolar.Count) return null;

            string sadeEtiket = MetinYardimcisi.Sadelestir(ayar.SablonMetni);
            var satirlar = tablolar[ayar.Tablo].Elements<TableRow>().ToList();

            for (int s = 0; s < satirlar.Count; s++)
            {
                foreach (var (hucre, sutun) in IzgaraHucreleri(satirlar[s]))
                {
                    if (!MetinYardimcisi.Sadelestir(HucreMetni(hucre)).Contains(sadeEtiket)) continue;

                    var birlesikHucreler = new List<TableCell> { hucre };
                    for (int alt = s + 1; alt < satirlar.Count; alt++)
                    {
                        var devam = IzgaraHucreleri(satirlar[alt]).FirstOrDefault(x => x.Sutun == sutun).Hucre;
                        var vMerge = devam?.TableCellProperties?.VerticalMerge;
                        if (devam == null || vMerge == null || vMerge.Val?.Value == MergedCellValues.Restart) break;
                        birlesikHucreler.Add(devam);
                    }

                    return birlesikHucreler.Any(ResimVar);
                }
            }
            return null;
        }

        private bool? OnayDoluMu(List<Table> tablolar, BolgeAyari ayar)
        {
            if (ayar.Tablo >= tablolar.Count) return null;
            var satirlar = tablolar[ayar.Tablo].Elements<TableRow>().ToList();
            if (ayar.Satir >= satirlar.Count) return null;
            var hucreler = satirlar[ayar.Satir].Elements<TableCell>().ToList();
            if (ayar.Sutun >= hucreler.Count) return null;

            var hucre = hucreler[ayar.Sutun];
            return ResimVar(hucre) || MetinYardimcisi.SablonDisiMetinVar(HucreMetni(hucre), ayar.SablonMetni);
        }

        private static bool ResimVar(OpenXmlElement hucre) =>
            hucre.Descendants().Any(e => e.LocalName is "drawing" or "pict" or "imagedata" or "blip");

        // Hücreleri, yatay birleştirmeyi (gridSpan) hesaba katarak ızgara sütun numarasıyla döndürür
        private static IEnumerable<(TableCell Hucre, int Sutun)> IzgaraHucreleri(TableRow satir)
        {
            int sutun = satir.TableRowProperties?.GetFirstChild<GridBefore>()?.Val?.Value ?? 0;
            foreach (var hucre in satir.Elements<TableCell>())
            {
                yield return (hucre, sutun);
                sutun += hucre.TableCellProperties?.GridSpan?.Val?.Value ?? 1;
            }
        }
    }
}
