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

        // OkunamayanAlanlar görünen adları tutar (ör. "Doğum tarihi (okunan "..." beklenen biçimde değil)").
        // Veri tabanından okunan belgede OkunamayanAnahtarlar boştur; alanın okunup okunamadığı buradan bulunur.
        public static bool OkunamadiMi(Ek16Belgesi belge, string anahtar)
        {
            string ad = AlanAdi(anahtar);
            return belge.OkunamayanAlanlar.Any(o => o == ad || o.StartsWith(ad + " (", StringComparison.Ordinal));
        }

        // Kurallar veri tabanından okunan belgede yeniden çalıştırılacaksa (admin alan düzeltmesi) okunamayan
        // anahtarlar görünen adlardan geri kurulur
        public static void OkunamayanAnahtarlariGeriKur(Ek16Belgesi belge)
        {
            belge.OkunamayanAnahtarlar = new HashSet<string>(AlanAdlari.Keys.Where(a => OkunamadiMi(belge, a)));
        }

        // ---------- Admin'in alan düzeltmesi ----------

        // Belge detayında gösterilen ve admin'in düzeltebildiği alanlar, Ek-16'daki sırayla
        public static readonly IReadOnlyList<string> DuzeltilebilirAlanlar = new[]
        {
            "TcKimlikUyruk", "AdSoyad", "OncekiStajGunu", "DogumTarihi", "OgretimYili", "OgrenciNo", "EpostaTelefon",
            "IkametgahAdresi", "SaglikYardimStatusu", "FirmaAdi", "YurtdisiStaji", "HizmetAlani", "StajBaslamaTarihi",
            "FirmaTelefon", "StajBitisTarihi", "FirmaFaks", "StajGunSayisi", "FirmaEposta", "HaftaSonuCalisma", "FirmaWeb",
            "CalisanSayisi", "MuhendisSayisi", "UcretAliyor", "FirmaAdres", "IsverenAdSoyad", "IsverenUnvan",
            "IsverenEposta", "IsverenTelefon", "KaseImza", "OgrenciOnayi", "DanismanOnayi"
        };

        // Seçmeli alanların seçenekleri (diğerleri metin kutusu)
        public static IReadOnlyList<string>? Secenekler(string anahtar) => anahtar switch
        {
            "YurtdisiStaji" or "HaftaSonuCalisma" or "UcretAliyor" => new[] { "", "E", "H" },
            "SaglikYardimStatusu" => new[] { "", "1", "2", "3", "4", "5", "6" },
            "KaseImza" => new[] { "Var", "Yok" },
            "OgrenciOnayi" or "DanismanOnayi" => new[] { "Boş", "Dolu" },
            _ => null
        };

        // Alanın belge detayında görünen değeri (boş metin = belgede boş)
        public static string AlanDegeri(Ek16Belgesi b, string anahtar)
        {
            static string Tarih(DateTime? t) => t == null || t == default(DateTime) ? "" : t.Value.ToString("dd.MM.yyyy");
            static string EH(bool? d) => d == null ? "" : d.Value ? "E" : "H";
            static string Birlestir(string a, string c) =>
                string.Join(" / ", new[] { a, c }.Where(x => !string.IsNullOrWhiteSpace(x)));

            return anahtar switch
            {
                "TcKimlikUyruk" => Birlestir(b.TcKimlikNo, b.Uyruk),
                "AdSoyad" => b.AdSoyad,
                "OncekiStajGunu" => b.OncekiStajGunu?.ToString() ?? "",
                "DogumTarihi" => Tarih(b.DogumTarihi),
                "OgretimYili" => b.OgretimYili,
                "OgrenciNo" => b.OgrenciNo,
                "EpostaTelefon" => Birlestir(b.OgrenciEposta, b.OgrenciTelefonu),
                "IkametgahAdresi" => b.OgrenciAdresi,
                "SaglikYardimStatusu" => b.SaglikYardimStatusu switch { null => "", 0 => "birden fazla işaretli", var s => s.ToString()! },
                "FirmaAdi" => b.FirmaAdi,
                "YurtdisiStaji" => EH(b.YurtdisiStajiMi),
                "HizmetAlani" => b.FirmaHizmetAlani,
                "StajBaslamaTarihi" => Tarih(b.BaslangicTarihi),
                "FirmaTelefon" => b.FirmaTelefonu,
                "StajBitisTarihi" => Tarih(b.BitisTarihi),
                "FirmaFaks" => b.FirmaFaksNo,
                "StajGunSayisi" => b.ToplamIsGunu > 0 ? b.ToplamIsGunu.ToString() : "",
                "FirmaEposta" => b.FirmaEposta,
                "HaftaSonuCalisma" => EH(b.HaftaSonuCalisiliyorMu),
                "FirmaWeb" => b.FirmaWebAdresi,
                "CalisanSayisi" => b.CalisanSayisi?.ToString() ?? "",
                "MuhendisSayisi" => b.IsyerindekiMuhendisSayisi?.ToString() ?? "",
                "UcretAliyor" => EH(b.UcretAliyorMu),
                "FirmaAdres" => b.FirmaAdresi,
                "IsverenAdSoyad" => b.IsverenAdSoyad,
                "IsverenUnvan" => b.IsverenUnvani,
                "IsverenEposta" => b.IsverenEposta,
                "IsverenTelefon" => b.IsverenTelefonu,
                "KaseImza" => b.KaseVeImzaVarMi ? "Var" : "Yok",
                "OgrenciOnayi" => b.OgrenciOnayVarMi ? "Dolu" : "Boş",
                "DanismanOnayi" => b.DanismanOnayVarMi ? "Dolu" : "Boş",
                _ => ""
            };
        }

        // Admin'in yazdığı değeri belgeye yazar. Değer biçime uymuyorsa (tarih, sayı, E/H ...) belge değişmez,
        // hata mesajı döner. Boş metin alanı belgede boş yapar.
        public static bool AlanaYaz(Ek16Belgesi b, string anahtar, string metin, out string hata)
        {
            hata = string.Empty;
            metin = metin.Trim();
            string ad = AlanAdi(anahtar);

            bool TarihCevir(out DateTime? tarih)
            {
                tarih = null;
                if (metin.Length == 0) return true;
                if (DateTime.TryParseExact(metin, TarihBicimleri, CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
                {
                    tarih = t;
                    return true;
                }
                return false;
            }

            bool SayiCevir(out int? sayi)
            {
                sayi = null;
                if (metin.Length == 0) return true;
                if (int.TryParse(metin.Replace(" ", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out int s) && s >= 0)
                {
                    sayi = s;
                    return true;
                }
                return false;
            }

            bool EvetHayirCevir(out bool? deger)
            {
                deger = null;
                switch (metin.ToUpper(new CultureInfo("tr-TR")))
                {
                    case "": return true;
                    case "E": case "EVET": deger = true; return true;
                    case "H": case "HAYIR": deger = false; return true;
                    default: return false;
                }
            }

            switch (anahtar)
            {
                case "TcKimlikUyruk":
                    (b.TcKimlikNo, b.Uyruk) = IkiyeAyir(metin);
                    b.TcKimlikNo = b.TcKimlikNo.Replace(" ", "");
                    return true;
                case "AdSoyad": b.AdSoyad = metin; return true;
                case "OgretimYili": b.OgretimYili = metin; return true;
                case "OgrenciNo": b.OgrenciNo = metin.Replace(" ", ""); return true;
                case "IkametgahAdresi": b.OgrenciAdresi = metin; return true;
                case "EpostaTelefon":
                    var (birinci, ikinci) = IkiyeAyir(metin);
                    (b.OgrenciEposta, b.OgrenciTelefonu) = birinci.Contains('@') || ikinci.Length == 0 && !birinci.Any(char.IsDigit)
                        ? (birinci, ikinci) : (ikinci, birinci);
                    return true;
                case "FirmaAdi": b.FirmaAdi = metin; return true;
                case "HizmetAlani": b.FirmaHizmetAlani = metin; return true;
                case "FirmaTelefon": b.FirmaTelefonu = metin; return true;
                case "FirmaFaks": b.FirmaFaksNo = metin; return true;
                case "FirmaEposta": b.FirmaEposta = metin; return true;
                case "FirmaWeb": b.FirmaWebAdresi = metin; return true;
                case "FirmaAdres": b.FirmaAdresi = metin; return true;
                case "IsverenAdSoyad": b.IsverenAdSoyad = metin; return true;
                case "IsverenUnvan": b.IsverenUnvani = metin; return true;
                case "IsverenEposta": b.IsverenEposta = metin; return true;
                case "IsverenTelefon": b.IsverenTelefonu = metin; return true;

                case "DogumTarihi" when TarihCevir(out var dogum): b.DogumTarihi = dogum; return true;
                case "StajBaslamaTarihi" when TarihCevir(out var baslama): b.BaslangicTarihi = baslama ?? default; return true;
                case "StajBitisTarihi" when TarihCevir(out var bitis): b.BitisTarihi = bitis ?? default; return true;
                case "DogumTarihi" or "StajBaslamaTarihi" or "StajBitisTarihi":
                    hata = $"{ad}: \"{metin}\" tarih değil (gg.aa.yyyy).";
                    return false;

                case "OncekiStajGunu" when SayiCevir(out var onceki): b.OncekiStajGunu = onceki; return true;
                case "CalisanSayisi" when SayiCevir(out var calisan): b.CalisanSayisi = calisan; return true;
                case "MuhendisSayisi" when SayiCevir(out var muhendis): b.IsyerindekiMuhendisSayisi = muhendis; return true;
                case "StajGunSayisi" when SayiCevir(out var gun): b.ToplamIsGunu = gun ?? 0; return true;
                case "OncekiStajGunu" or "CalisanSayisi" or "MuhendisSayisi" or "StajGunSayisi":
                    hata = $"{ad}: \"{metin}\" sayı değil.";
                    return false;

                case "YurtdisiStaji" when EvetHayirCevir(out var yurtdisi): b.YurtdisiStajiMi = yurtdisi; return true;
                case "HaftaSonuCalisma" when EvetHayirCevir(out var haftaSonu): b.HaftaSonuCalisiliyorMu = haftaSonu; return true;
                case "UcretAliyor" when EvetHayirCevir(out var ucret): b.UcretAliyorMu = ucret; return true;
                case "YurtdisiStaji" or "HaftaSonuCalisma" or "UcretAliyor":
                    hata = $"{ad}: \"{metin}\" E ya da H olmalı.";
                    return false;

                case "SaglikYardimStatusu":
                    if (metin.Length == 0) { b.SaglikYardimStatusu = null; return true; }
                    if (int.TryParse(metin, out int statu) && statu is >= 1 and <= 6) { b.SaglikYardimStatusu = statu; return true; }
                    hata = $"{ad}: 1-6 arasında bir sayı olmalı.";
                    return false;

                case "KaseImza": b.KaseVeImzaVarMi = metin == "Var"; return true;
                case "OgrenciOnayi": b.OgrenciOnayVarMi = metin == "Dolu"; return true;
                case "DanismanOnayi": b.DanismanOnayVarMi = metin == "Dolu"; return true;
            }

            hata = $"{ad} düzeltilemez.";
            return false;
        }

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
            // Taşan el yazısı (yalnızca OCR yolu): e-posta / telefon komşu hücreden alındıysa raporda bilgi notu
            belge.KomsuHucreNotu = belge.GoruntudenOkunduMu && analiz.KomsuHucredenAlinanlar.TryGetValue("EpostaTelefon", out var kaynaklar)
                ? $"E-posta / telefon komşu hücreden alındı ({string.Join(", ", kaynaklar.Select(AlanAdi))} hücresine taşmış el yazısı)."
                : string.Empty;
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
