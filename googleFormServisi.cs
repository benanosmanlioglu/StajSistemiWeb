using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using StajSistemi.Modeller;

namespace StajSistemi.Servisler
{
    // Google Form'daki bir soru: başlık, entry kimliği, tür ve (seçmeli sorularda) seçenekler.
    // Kimlikler koda gömülmez; her gönderimde formun sayfasından okunur.
    public record FormSorusu(string Baslik, long EntryKimligi, int Tur, IReadOnlyList<string> Secenekler, bool Zorunlu)
    {
        // Google Forms soru türleri (FB_PUBLIC_LOAD_DATA_ içindeki sayılar)
        public const int KisaYanit = 0, Paragraf = 1, CoktanSecmeli = 2, AcilirListe = 3, OnayKutulari = 4, TarihTuru = 9;

        public bool SecmeliMi => Tur is CoktanSecmeli or AcilirListe or OnayKutulari;
    }

    // Bir gönderimin sonucu: belgeye kaydedilir, öğrenci ve admin sayfalarında gösterilir
    public class GoogleFormGonderimSonucu
    {
        public bool Basarili { get; init; }
        public string Mesaj { get; init; } = string.Empty;
        public DateTime Zaman { get; init; } = DateTime.Now;

        // "Soru başlığı → gönderilen değer"
        public List<string> Gonderilenler { get; init; } = new();

        // Ek-16 alanlarından biriyle eşleşmeyen ya da değeri gönderilemeyen sorular (boş kalır)
        public List<string> Eslesmeyenler { get; init; } = new();
    }

    // Öğrencinin girdiği Google Form'u açar, sorularını okur, başlıklarına göre Ek-16 alanlarıyla eşler
    // ve formResponse adresine POST eder (isterler 4.6).
    public class GoogleFormServisi
    {
        private readonly HttpClient _http;

        public GoogleFormServisi(HttpClient http)
        {
            _http = http;
        }

        // ---------- URL doğrulama ----------

        // https olmalı ve gerçekten bir Google Form adresi olmalı (docs.google.com/forms/... veya kısa hali forms.gle/...).
        // Formun düzenleme adresi (/edit) kabul edilmez: oturum açmadan açılamaz, öğrencinin gönderme bağlantısı gerekir.
        public static bool UrlGecerliMi(string? metin, out Uri? adres, out string uyari)
        {
            uyari = string.Empty;
            adres = null;

            if (string.IsNullOrWhiteSpace(metin))
            {
                uyari = "Google Form adresi boş bırakılamaz.";
                return false;
            }

            if (!Uri.TryCreate(metin.Trim(), UriKind.Absolute, out adres) || adres.Scheme != Uri.UriSchemeHttps)
            {
                uyari = "Adres https:// ile başlayan geçerli bir web adresi olmalı.";
                return false;
            }

            string sunucu = adres.Host.ToLowerInvariant();
            bool docsFormu = sunucu == "docs.google.com" && adres.AbsolutePath.StartsWith("/forms/", StringComparison.OrdinalIgnoreCase);
            bool kisaLink = sunucu == "forms.gle" && adres.AbsolutePath.Length > 1;
            if (!docsFormu && !kisaLink)
            {
                uyari = "Bu bir Google Form adresi değil. Adres docs.google.com/forms/... ya da forms.gle/... olmalı.";
                return false;
            }

            if (docsFormu && Regex.IsMatch(adres.AbsolutePath, @"/(edit|prefill)\b", RegexOptions.IgnoreCase))
            {
                uyari = "Formun düzenleme adresi girilmiş. Formda \"Gönder\" > bağlantı simgesinden alınan yanıtlama adresini girin.";
                return false;
            }

            return true;
        }

        // ---------- Gönderim ----------

        public async Task<GoogleFormGonderimSonucu> GonderAsync(string formUrl, Ek16Belgesi belge, Ogrenci ogrenci, CancellationToken iptal = default)
        {
            if (!UrlGecerliMi(formUrl, out Uri? adres, out string uyari))
                return Basarisiz(uyari);

            try
            {
                // 1) Form sayfası: forms.gle kısa bağlantısı docs.google.com'a yönlenir
                using var sayfaCevabi = await _http.GetAsync(adres, iptal);
                string sayfa = await sayfaCevabi.Content.ReadAsStringAsync(iptal);
                Uri sonAdres = sayfaCevabi.RequestMessage?.RequestUri ?? adres!;

                if (OturumIsteniyorMu(sayfaCevabi.StatusCode, sonAdres))
                    return Basarisiz("Form, Google hesabıyla oturum açmayı gerektiriyor; sistem oturum açamaz. " +
                                     "Form sahibi Ayarlar > Yanıtlar bölümünde oturum açma / kuruluş kısıtlamasını kapatmalı.");

                if (sonAdres.AbsolutePath.Contains("closedform", StringComparison.OrdinalIgnoreCase))
                    return Basarisiz("Form kapalı: artık yanıt kabul etmiyor.");

                if (!sayfaCevabi.IsSuccessStatusCode)
                    return Basarisiz($"Form sayfası açılamadı (HTTP {(int)sayfaCevabi.StatusCode}).");

                var sorular = SorulariOku(sayfa, out int sayfaSayisi);
                if (sorular == null)
                    return Basarisiz("Form sayfasındaki soru listesi okunamadı (sayfa Google Form'a benzemiyor).");

                // 2) Sorular Ek-16 alanlarıyla eşlenir
                var alanlar = new List<KeyValuePair<string, string>>();
                var gonderilenler = new List<string>();
                var eslesmeyenler = new List<string>();

                foreach (var soru in sorular)
                {
                    var alan = AlanBul(soru.Baslik);
                    if (alan == null)
                    {
                        eslesmeyenler.Add(soru.Baslik);
                        continue;
                    }

                    // Bilinçli boş bırakılan soru (ör. "Devam Etmediği Günler"): değer gönderilmez, eşleşmeyen soru sayılmaz
                    if (alan.BilincliBos)
                    {
                        gonderilenler.Add($"{soru.Baslik} → {BilincliBosMetni}");
                        continue;
                    }

                    string deger = alan.Deger(belge, ogrenci, soru.Tur == FormSorusu.TarihTuru);
                    if (string.IsNullOrWhiteSpace(deger))
                    {
                        eslesmeyenler.Add($"{soru.Baslik} ({alan.Ad} belgede boş)");
                        continue;
                    }

                    if (soru.SecmeliMi)
                    {
                        string? secenek = SecenekBul(soru.Secenekler, deger);
                        if (secenek == null)
                        {
                            eslesmeyenler.Add($"{soru.Baslik} (\"{deger}\" seçeneklerde yok)");
                            continue;
                        }
                        deger = secenek;
                    }

                    alanlar.Add(new($"entry.{soru.EntryKimligi}", deger));
                    gonderilenler.Add($"{soru.Baslik} → {deger}");
                }

                // 3) formResponse adresine POST: çok sayfalı formlarda bütün sayfalar "görülmüş" sayılır
                alanlar.Add(new("fvv", "1"));
                alanlar.Add(new("pageHistory", string.Join(",", Enumerable.Range(0, sayfaSayisi))));
                var fbzx = Regex.Match(sayfa, "name=\"fbzx\" value=\"([^\"]+)\"");
                if (fbzx.Success) alanlar.Add(new("fbzx", fbzx.Groups[1].Value));

                Uri gonderimAdresi = GonderimAdresi(sayfa, sonAdres);
                using var gonderimCevabi = await _http.PostAsync(gonderimAdresi, new FormUrlEncodedContent(alanlar), iptal);
                Uri gonderimSonAdresi = gonderimCevabi.RequestMessage?.RequestUri ?? gonderimAdresi;

                if (OturumIsteniyorMu(gonderimCevabi.StatusCode, gonderimSonAdresi))
                    return Basarisiz("Form, yanıt göndermek için Google hesabıyla oturum açmayı gerektiriyor.", gonderilenler, eslesmeyenler);

                if (!gonderimCevabi.IsSuccessStatusCode)
                {
                    var bosZorunlular = sorular.Where(s => s.Zorunlu && eslesmeyenler.Any(e => e == s.Baslik || e.StartsWith(s.Baslik + " ("))).Select(s => s.Baslik).ToList();
                    string ek = bosZorunlular.Count > 0 ? $" Boş kalan zorunlu sorular: {string.Join(", ", bosZorunlular)}." : "";
                    return Basarisiz($"Google yanıtı kabul etmedi (HTTP {(int)gonderimCevabi.StatusCode}).{ek}", gonderilenler, eslesmeyenler);
                }

                return new GoogleFormGonderimSonucu
                {
                    Basarili = true,
                    Mesaj = eslesmeyenler.Count == 0
                        ? "Form gönderildi; bütün sorular dolduruldu."
                        : $"Form gönderildi; {eslesmeyenler.Count} soru boş bırakıldı.",
                    Gonderilenler = gonderilenler,
                    Eslesmeyenler = eslesmeyenler
                };
            }
            catch (TaskCanceledException) when (!iptal.IsCancellationRequested)
            {
                return Basarisiz("Google Form'a bağlanırken zaman aşımı oldu (internet bağlantısı yok ya da yavaş).");
            }
            catch (HttpRequestException ex)
            {
                return Basarisiz($"Google Form'a bağlanılamadı (internet bağlantısı yok ya da Google'a erişilemiyor): {ex.Message}");
            }
        }

        private static GoogleFormGonderimSonucu Basarisiz(string mesaj, List<string>? gonderilenler = null, List<string>? eslesmeyenler = null) =>
            new() { Basarili = false, Mesaj = mesaj, Gonderilenler = gonderilenler ?? new(), Eslesmeyenler = eslesmeyenler ?? new() };

        // Oturum isteyen formlar 401 verir ya da accounts.google.com'a yönlendirir
        private static bool OturumIsteniyorMu(HttpStatusCode kod, Uri sonAdres) =>
            kod is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
            || sonAdres.Host.Equals("accounts.google.com", StringComparison.OrdinalIgnoreCase)
            || sonAdres.AbsolutePath.Contains("ServiceLogin", StringComparison.OrdinalIgnoreCase);

        // Formun kendi <form action="..."> adresi; bulunamazsa .../viewform → .../formResponse
        private static Uri GonderimAdresi(string sayfa, Uri sonAdres)
        {
            var eylem = Regex.Match(sayfa, "<form[^>]*action=\"(https://docs\\.google\\.com/forms/[^\"]+/formResponse)\"", RegexOptions.IgnoreCase);
            if (eylem.Success) return new Uri(WebUtility.HtmlDecode(eylem.Groups[1].Value));

            string yol = Regex.Replace(sonAdres.AbsolutePath, @"/viewform$", "/formResponse", RegexOptions.IgnoreCase);
            if (!yol.EndsWith("/formResponse", StringComparison.OrdinalIgnoreCase)) yol = yol.TrimEnd('/') + "/formResponse";
            return new Uri($"https://docs.google.com{yol}");
        }

        // ---------- Form sayfasını okuma ----------

        // Google Forms soruları sayfadaki "FB_PUBLIC_LOAD_DATA_ = [...]" JSON dizisinde taşır:
        // veri[1][1] soru listesi; her soru [kimlik, başlık, açıklama, tür, [[entryKimligi, seçenekler, zorunlu, ...]], ...]
        // Başlık/açıklama (6), bölüm (8), resim (11) ve video (12) öğelerinin entry'si yoktur; bölüm sayfa sayısını artırır.
        public static List<FormSorusu>? SorulariOku(string sayfa, out int sayfaSayisi)
        {
            sayfaSayisi = 1;
            var eslesme = Regex.Match(sayfa, @"FB_PUBLIC_LOAD_DATA_\s*=\s*(\[.*?\])\s*;\s*</script>", RegexOptions.Singleline);
            if (!eslesme.Success) return null;

            try
            {
                using var belge = JsonDocument.Parse(eslesme.Groups[1].Value);
                var ogeler = belge.RootElement[1][1];
                if (ogeler.ValueKind != JsonValueKind.Array) return null;

                var sorular = new List<FormSorusu>();
                foreach (var oge in ogeler.EnumerateArray())
                {
                    int tur = oge.GetArrayLength() > 3 && oge[3].ValueKind == JsonValueKind.Number ? oge[3].GetInt32() : -1;
                    if (tur == 8) { sayfaSayisi++; continue; }

                    if (oge.GetArrayLength() <= 4 || oge[4].ValueKind != JsonValueKind.Array || oge[4].GetArrayLength() == 0)
                        continue; // entry'si olmayan öğe (başlık, resim, video)

                    var girdi = oge[4][0];
                    string baslik = oge[1].ValueKind == JsonValueKind.String ? oge[1].GetString()!.Trim() : string.Empty;
                    long entry = girdi[0].GetInt64();
                    bool zorunlu = girdi.GetArrayLength() > 2 && girdi[2].ValueKind == JsonValueKind.Number && girdi[2].GetInt32() == 1;

                    var secenekler = new List<string>();
                    if (girdi.GetArrayLength() > 1 && girdi[1].ValueKind == JsonValueKind.Array)
                    {
                        foreach (var secenek in girdi[1].EnumerateArray())
                        {
                            if (secenek.ValueKind == JsonValueKind.Array && secenek.GetArrayLength() > 0
                                && secenek[0].ValueKind == JsonValueKind.String && secenek[0].GetString() is { Length: > 0 } metin)
                                secenekler.Add(metin);
                        }
                    }

                    sorular.Add(new FormSorusu(baslik, entry, tur, secenekler, zorunlu));
                }
                return sorular;
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or IndexOutOfRangeException or FormatException)
            {
                return null;
            }
        }

        // ---------- Soru başlığı → Ek-16 alanı ----------

        // Bir Ek-16 alanı: görünen ad, başlıkta aranacak anahtar kelime kuralı ve forma gidecek değer.
        // tarihTuru: soru Google Forms'ta TARİH türündeyse true → YYYY-MM-DD; metin sorusunda gg.aa.yyyy
        // BilincliBos: soru tanınır ama değer gönderilmez (Ek-16'da karşılığı yok, staj sonunda doldurulur)
        public record FormAlani(string Ad, Func<Baslik, bool> Eslesir, Func<Ek16Belgesi, Ogrenci, bool, string> Deger, bool BilincliBos = false);

        // Bilinçli boş bırakılan sorunun sonuç tablosunda görünen değeri
        public const string BilincliBosMetni = "(bilinçli olarak boş bırakıldı)";

        // Başlığın normalleştirilmiş hali: Türkçe karakterler sadeleşir, büyük/küçük harf ve noktalama yok sayılır.
        // "T.C. Kimlik No / Uyruk" → kelimeler {tc, kimlik, no, uyruk}; "E-posta" → {eposta}
        public class Baslik
        {
            public string Duz { get; }
            public string[] Kelimeler { get; }

            public Baslik(string metin)
            {
                Duz = Sadelestir(metin);
                Kelimeler = Duz.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            }

            public bool Kelime(params string[] adaylar) => Kelimeler.Any(k => adaylar.Contains(k));
            public bool Baslar(params string[] onekler) => Kelimeler.Any(k => onekler.Any(k.StartsWith));
            public bool Icerir(string parca) => Duz.Replace(" ", "").Contains(parca);
        }

        public static string Sadelestir(string metin)
        {
            var sb = new StringBuilder();
            foreach (char c in metin.ToLower(new CultureInfo("tr-TR")))
            {
                sb.Append(c switch
                {
                    'ç' => "c", 'ğ' => "g", 'ı' => "i", 'ö' => "o", 'ş' => "s", 'ü' => "u",
                    'â' => "a", 'î' => "i", 'û' => "u",
                    '-' or '.' or '\'' or '’' => "",
                    _ when char.IsLetterOrDigit(c) => c.ToString(),
                    _ => " "
                });
            }
            return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
        }

        private static bool Isletme(Baslik b) => b.Baslar("isletme", "firma", "kurum", "isyeri", "sirket");

        // Başka bir kişiyi soran başlıklar ("Danışman hocanızın adı soyadı", "İşveren telefonu") öğrenci alanlarıyla eşlenmez
        private static bool BaskaKisi(Baslik b) =>
            b.Baslar("danisman", "hoca", "yetkili", "isveren", "muhendis", "veli", "sorumlu", "amir", "imza");

        private static string Tarih(DateTime? t, bool tarihTuru) =>
            t == null || t == default(DateTime) ? "" : t.Value.ToString(tarihTuru ? "yyyy-MM-dd" : "dd.MM.yyyy", CultureInfo.InvariantCulture);

        private static string Ilk(params string?[] degerler) => degerler.FirstOrDefault(d => !string.IsNullOrWhiteSpace(d))?.Trim() ?? "";

        private static string UyrukMetni(Ek16Belgesi b, Ogrenci o) => Ilk(b.Uyruk, o.Uyruk);

        private static bool YabanciMi(Ek16Belgesi b, Ogrenci o) =>
            !UyrukCevirici.TryCevir(UyrukMetni(b, o), out var u) ? !string.IsNullOrEmpty(UyrukMetni(b, o)) : u == UyrukTuru.Yabanci;

        // Sıra önemlidir: ilk eşleşen alan kullanılır ("İşletme Adresi" öğrencinin adresinden, "Öğrenci No" TC'den önce denenir).
        // Kimlik bilgileri (no, ad, soyad, TC/uyruk, doğum tarihi) veri tabanındaki öğrenci kaydından alınır:
        // 4.3 kuralı belgeyle eşleştiğini doğruladı, OCR harf hatası forma taşınmaz. Staj ve işletme bilgileri Ek-16'dan gelir.
        public static readonly IReadOnlyList<FormAlani> Alanlar = new List<FormAlani>
        {
            // Hocanın formundaki Ek-17 sütunu: staj başlarken bilinmez, bu yüzden bilinçli boş gönderilir
            new("Devam etmediği günler", b => b.Baslar("devam"), (e, o, t) => "", BilincliBos: true),
            new("İşletme adresi", b => Isletme(b) && b.Baslar("adres"), (e, o, t) => e.FirmaAdresi.Trim()),
            new("İşletme telefonu", b => Isletme(b) && (b.Baslar("telefon", "gsm") || b.Kelime("tel")), (e, o, t) => e.FirmaTelefonu.Trim()),
            new("İşletme e-postası", b => Isletme(b) && b.Baslar("eposta", "mail"), (e, o, t) => e.FirmaEposta.Trim()),
            new("İşletme adı", b => Isletme(b) && (b.Kelime("ad", "adi", "isim", "ismi", "unvan", "unvani") || b.Kelimeler.Length == 1),
                (e, o, t) => e.FirmaAdi.Trim()),
            new("Öğrenci no", b => b.Baslar("ogrenci", "okul") && (b.Kelime("no") || b.Baslar("numara")), (e, o, t) => o.OgrenciNo),
            new("TC kimlik no / uyruk", b => b.Kelime("tc") || b.Baslar("kimlik"),
                (e, o, t) => o.TcKimlikNo + (YabanciMi(e, o) ? $" / {UyrukMetni(e, o)}" : "")),
            new("Uyruk", b => b.Baslar("uyru"), (e, o, t) => UyrukMetni(e, o)),
            new("Ad soyad", b => b.Kelime("ad", "adi", "isim") && b.Baslar("soyad"), (e, o, t) => $"{o.Ad} {o.Soyad}".Trim()),
            new("Soyad", b => b.Baslar("soyad"), (e, o, t) => o.Soyad),
            new("Ad", b => b.Kelime("ad", "adi", "isim", "ismi"), (e, o, t) => o.Ad),
            new("Doğum tarihi", b => b.Baslar("dogum"), (e, o, t) => Tarih(o.DogumTarihi, t)),
            new("E-posta", b => b.Baslar("eposta", "mail"), (e, o, t) => Ilk(e.OgrenciEposta, o.Eposta)),
            new("Telefon", b => b.Baslar("telefon", "gsm", "cep") || b.Kelime("tel"), (e, o, t) => Ilk(e.OgrenciTelefonu, o.Telefon)),
            new("Sağlık yardım statüsü", b => b.Baslar("saglik"),
                (e, o, t) => e.SaglikYardimStatusu is >= 1 and <= 6 ? e.SaglikYardimStatusu.Value.ToString()
                           : o.SaglikYardimStatusu is >= 1 and <= 6 ? o.SaglikYardimStatusu.ToString() : ""),
            new("Staj başlangıç tarihi", b => b.Baslar("basla"), (e, o, t) => Tarih(e.BaslangicTarihi, t)),
            new("Staj bitiş tarihi", b => b.Baslar("bitis"), (e, o, t) => Tarih(e.BitisTarihi, t)),
            new("Staj gün sayısı", b => b.Baslar("gun") && !b.Baslar("devam"), (e, o, t) => e.ToplamIsGunu > 0 ? e.ToplamIsGunu.ToString() : ""),
            new("Yurtdışı stajı (E/H)", b => b.Icerir("yurtdisi"), (e, o, t) => e.YurtdisiStajiMi switch { true => "E", false => "H", null => "" }),
            new("Bölüm", b => b.Baslar("bolum"), (e, o, t) => o.Bolum),
            new("Öğretim yılı", b => b.Baslar("ogretim", "donem"), (e, o, t) => e.OgretimYili.Trim()),
            new("İkametgâh adresi", b => b.Baslar("adres", "ikamet"), (e, o, t) => Ilk(e.OgrenciAdresi, o.Adres)),
        };

        public static FormAlani? AlanBul(string soruBasligi)
        {
            var baslik = new Baslik(soruBasligi);
            if (baslik.Kelimeler.Length == 0 || BaskaKisi(baslik)) return null;
            return Alanlar.FirstOrDefault(a => a.Eslesir(baslik));
        }

        // Seçmeli sorularda değer seçeneklerden biri olmalı: birebir, "1 - ..." gibi değerle başlayan seçenek
        // ya da E/H için Evet/Hayır
        private static string? SecenekBul(IReadOnlyList<string> secenekler, string deger)
        {
            string d = Sadelestir(deger);
            string[] esdegerler = d switch { "e" => new[] { "e", "evet" }, "h" => new[] { "h", "hayir" }, _ => new[] { d } };

            return secenekler.FirstOrDefault(s => esdegerler.Contains(Sadelestir(s)))
                ?? secenekler.FirstOrDefault(s =>
                {
                    string ss = Sadelestir(s);
                    return esdegerler.Any(x => ss.StartsWith(x + " ") && !char.IsDigit(ss[x.Length + 1]));
                });
        }
    }
}
