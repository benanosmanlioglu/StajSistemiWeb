namespace GorselIslemeApi.Modeller
{
    // sablon.json dosyasının karşılığı: resmi Ek-16'nın tablo yapısı, alan etiketleri,
    // özel bölgeler (kutular, kaşe, onaylar) ve görüntü işleme eşikleri.
    public class SablonAyarlari
    {
        public List<SablonTablosu> Tablolar { get; set; } = new();

        public KutuGrubuAyari SaglikKutulari { get; set; } = new();
        public BolgeAyari KaseBolgesi { get; set; } = new();
        public BolgeAyari OgrenciOnayBolgesi { get; set; } = new();
        public BolgeAyari DanismanOnayBolgesi { get; set; } = new();

        public GoruntuEsikleri Goruntu { get; set; } = new();
    }

    // Resmi formdaki tablolar sırasıyla: 0 Öğrenci, 1 Staj yeri, 2 İşveren, 3 Onaylar
    public class SablonTablosu
    {
        public string Ad { get; set; } = string.Empty;
        public int SatirSayisi { get; set; }
        public List<SablonAlani> Alanlar { get; set; } = new();
    }

    public class SablonAlani
    {
        public string Anahtar { get; set; } = string.Empty;
        public string Etiket { get; set; } = string.Empty;
        // "Metin": değeri yanındaki hücrededir. "Kutu": yanındaki hücrede onay kutuları vardır.
        public string Tur { get; set; } = "Metin";

        // Değer hücresinin tablo içindeki adresi. Taranmış belgede hücre etikete bakılmadan buradan bulunur.
        public int Satir { get; set; } = -1;
        public int Sutun { get; set; } = -1;

        // OCR ile okunan değerin uyması gereken biçim (BicimDenetimi): Metin, TcUyruk, Tarih, Sayi,
        // Rakam, OgrenciNo, AdSoyad, Telefon, Eposta, EpostaTelefon, EvetHayir, OgretimYili, Web. Uymazsa alan "okunamadı" olur.
        public string Bicim { get; set; } = "Metin";
    }

    // Bir hücre adresi (tablo/satır/sütun) ve hücrenin içinde oransal bir alt bölge (0-1)
    public class BolgeAyari
    {
        public int Tablo { get; set; }
        public int Satir { get; set; }
        public int Sutun { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Genislik { get; set; } = 1;
        public double Yukseklik { get; set; } = 1;

        // Bölgede basılı olan şablon metni (ör. "İmza / Kaşe"); mürekkep ölçülürken maskelenir
        public string SablonMetni { get; set; } = string.Empty;

        // Fotoğrafta (OCR yolu) kelime kutusu olmadığı için şablon metni maskelenemez. Bu durumda yalnızca
        // basılı yazının bulunmadığı doldurma yerlerine (imza, tarih, ad yazılan boşluklar) bakılır.
        // Oranlar Daralt'ılmış bölgeye göredir (0-1). Liste boşsa bölge fotoğrafta "okunamadı" kalır.
        public List<OranselAlan> DoldurmaYerleri { get; set; } = new();
    }

    // Bir bölgenin içinde oransal (0-1) alt dikdörtgen
    public class OranselAlan
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Genislik { get; set; } = 1;
        public double Yukseklik { get; set; } = 1;
    }

    public class KutuGrubuAyari : BolgeAyari
    {
        public string Anahtar { get; set; } = "SaglikYardimStatusu";
        public int KutuSayisi { get; set; } = 6;
    }

    public class GoruntuEsikleri
    {
        // Kalibrasyon: sayfa bu genişliğe ölçeklenir, eşikler bu ölçeğe göredir
        public int SablonGenislikPx { get; set; } = 1700;
        public int PdfDpi { get; set; } = 200;
        public double EgiklikDuzeltmeMaksDerece { get; set; } = 10;
        public double EgiklikDuzeltmeMinDerece { get; set; } = 0.2;
        // Eğiklik açısı bu genişliğe küçültülmüş kopyada ölçülür (hız için; 0 = tam boyutta ölç)
        public int EgiklikOlcumGenislikPx { get; set; } = 850;

        // Tablo çizgisi tespiti
        public int YatayCizgiMinPx { get; set; } = 60;
        public int DikeyCizgiMinPx { get; set; } = 30;
        public double TabloMinGenislikOrani { get; set; } = 0.5;
        public int HucreMinPx { get; set; } = 15;
        public int SatirToleransPx { get; set; } = 12;
        // Aynı satırdaki iki komşu hücre arasındaki en büyük boşluk (aradaki çizgi kalınlığı)
        public int KomsuHucreAraligiPx { get; set; } = 13;
        public int HucreKenarPayiPx { get; set; } = 4;

        // Telefon/ekran fotoğraflarındaki ince desen (moiré) çizgi sanılmasın diye
        // tablo ve eğiklik aranmadan önce uygulanan Gauss bulanıklaştırma çekirdeği (tek sayı, 0 = yok)
        public int TabloBulanikCekirdekPx { get; set; } = 5;

        // Tablo ızgarasındaki kopuk çizgileri birleştirmek için genişletme çekirdeği (px)
        public int IzgaraBirlestirmePx { get; set; } = 3;

        // OCR kesitleri: değer hücresi kenardan bu kadar içeriden kesilir ve büyütülür; kesitler tek
        // görüntüde aralarında beyaz boşlukla alt alta dizilir, solda numara sütunu bulunur
        public int OcrHucrePayiPx { get; set; } = 2;
        public double OcrHucreBuyutme { get; set; } = 2.5;
        public int OcrKesitAraligiPx { get; set; } = 40;
        public int OcrNumaraSutunuPx { get; set; } = 120;

        // Mürekkep: gri değeri bu eşiğin altındaki pikseller mürekkep sayılır. Kâğıt fotoğraflarında
        // gölgeli kâğıt ve arkadaki sayfadan geçen silik yazı 150-170 arasındadır; bunlar sayılmasın diye 140
        public int MurekkepGriEsigi { get; set; } = 140;
        public int KelimeMaskePayiPx { get; set; } = 3;
        // Fotoğraflarda boş hücre 0, en az mürekkepli dolu hücre (tek harf "H") 0,006
        public double DoluAlanMurekkepEsigi { get; set; } = 0.003;
        public double KaseMurekkepEsigi { get; set; } = 0.02;
        public double OnayMurekkepEsigi { get; set; } = 0.006;

        // Onay kutuları
        public int KutuMinPx { get; set; } = 8;
        public int KutuMaksPx { get; set; } = 45;
        // Kutu içi mürekkep oranı: fotoğraflarda boş kutu 0, işaretli kutu 0,45-0,55
        public double KutuIsaretEsigi { get; set; } = 0.25;

        // Metinli PDF sayılması için ilk sayfadaki en az harf sayısı
        public int MetinliPdfMinHarf { get; set; } = 30;
    }
}
