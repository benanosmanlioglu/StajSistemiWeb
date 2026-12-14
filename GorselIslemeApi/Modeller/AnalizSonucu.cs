namespace GorselIslemeApi.Modeller
{
    // POST /analiz cevabı. Web sitesi bu JSON'u Ek16Belgesi'ne aktarır.
    public class AnalizSonucu
    {
        // false ise belge hiç okunamadı (ör. dönüştürülemeyen .doc); Hatalar'da sebebi yazar
        public bool BelgeOkunabildi { get; set; } = true;

        // Okuma yolu: "docx", "pdf-metin", "ocr"
        public string Kaynak { get; set; } = string.Empty;

        // Alan anahtarı → belgede yazan metin (yalnızca dolu alanlar)
        public Dictionary<string, string> OkunanAlanlar { get; set; } = new();

        // Etiketi bulunan ama değeri boş olan alanların anahtarları
        public List<string> BosAlanlar { get; set; } = new();

        // İşaretli kutular, "SaglikYardimStatusu.1" biçiminde
        public List<string> IsaretliKutular { get; set; } = new();

        public ImzaKaseDurumu ImzaKase { get; set; } = new();

        // Etiketi hiç bulunamayan ya da içeriği belirlenemeyen alanlar
        public List<string> OkunamayanAlanlar { get; set; } = new();

        // OCR'ın okuduğu ama beklenen biçime uymadığı için kabul edilmeyen değerler (anahtar → okunan metin).
        // Bu alanlar OkunamayanAlanlar'da da vardır; burada elle kontrol için ham metin durur.
        public Dictionary<string, string> BicimeUymayanlar { get; set; } = new();

        // Yalnızca OCR yolu: komşu hücreye taşmış metinden doldurulan alanlar (alan → değerin alındığı hücreler)
        public Dictionary<string, List<string>> KomsuHucredenAlinanlar { get; set; } = new();

        public List<string> Hatalar { get; set; } = new();
    }

    // null = belirlenemedi
    public class ImzaKaseDurumu
    {
        public bool? KaseImzaVar { get; set; }
        public bool? OgrenciOnayiDolu { get; set; }
        public bool? DanismanOnayiDolu { get; set; }
    }
}
