# Staj Evrak Doğrulama Sistemi

Öğrencinin yüklediği Ek-16 (Staj Kabul Formu) belgesini okuyup kurallara göre denetleyen, yöneticinin
belgeleri inceleyip Ek-17 listesini ürettiği web uygulaması.

Çözüm (`StajSistemi.slnx`) iki projeden oluşur:

| Proje | Görevi | Adres |
|---|---|---|
| `StajSistemiWeb` | Razor Pages web sitesi (öğrenci ve admin panelleri, kurallar, SQLite) | http://localhost:5037 |
| `GorselIslemeApi` | Belgeyi okuyan servis (.docx, .doc, .pdf, .jpg, .png; görüntüler için OCR) | http://localhost:5080 |

## Kurulum

### Gerekenler

- .NET 10 SDK
- LibreOffice: yalnızca eski `.doc` belgelerini `.docx`'e çevirmek için. Yolu
  `GorselIslemeApi/appsettings.json` içindeki `LibreOfficeYolu` ayarındadır.
- OCR.space API anahtarı: yalnızca fotoğraf, taranmış belge ve taranmış PDF okumak için.

### 1. Gizli ayarlar (user-secrets)

Parola ve API anahtarı depoda tutulmaz. Proje klasöründe şu komutları çalıştırıp `<...>` yerine
kendi değerlerinizi yazın:

```powershell
dotnet user-secrets set "VarsayilanYonetici:Sifre" "<admin parolası>" --project StajSistemiWeb.csproj
```

```powershell
dotnet user-secrets set "OcrSpace:ApiKey" "<OCR.space anahtarı>" --project GorselIslemeApi/GorselIslemeApi.csproj
```

- Yönetici parolası yalnızca veritabanında hiç yönetici yokken, ilk çalıştırmada kullanılır.
  Yöneticinin e-posta adresi `appsettings.json` içindeki `VarsayilanYonetici:Eposta` ayarındadır.
- user-secrets ayarları `Development` ortamında okunur; aşağıdaki `http` başlatma profili bu ortamı kullanır.

### 2. Çalıştırma

İki projeyi ayrı terminallerde başlatın (önce görüntü işleme servisi):

```powershell
dotnet run --project GorselIslemeApi/GorselIslemeApi.csproj --launch-profile http
```

```powershell
dotnet run --project StajSistemiWeb.csproj --launch-profile http
```

Ardından tarayıcıda http://localhost:5037 adresini açın. SQLite veritabanı (`stajsistemi.db`) ilk
çalıştırmada migration'larla otomatik oluşturulur.

### 3. Öğrenci hesapları

Öğrenciler hesaplarını giriş sayfasındaki **Hesap Oluştur** sekmesinden kendileri açar ve şifrelerini
kendileri belirler. Girilen bilgiler Ek-16 kurallarıyla aynı kurallardan geçer:

- T.C. kimlik no resmi algoritmaya uymalı; yabancı uyruklu öğrencinin numarası 11 hanelidir ve 99 ile başlar.
- Telefon `+90 532 123 45 67` biçiminde olmalı, e-posta geçerli olmalı.
- Adreste Mahalle, Cadde/Sokak/Bulvar, No, Daire ve İlçe/İl bulunmalı. İlçe ve il eğik çizgisiz yazılmışsa ("D:4 İzmit Kocaeli") Daire'den sonraki son iki kelime ilçe ve il sayılır.
- E-posta, öğrenci no ve kimlik no başka bir hesapta kayıtlı olmamalı.
- Şifre en az 8 karakter olmalı, en az bir harf ve bir rakam içermeli. Şifre özetlenerek (hash) saklanır.

Giriş öğrenci numarası ya da e-posta adresiyle yapılır. 5 hatalı denemede hesap kilitlenir, her deneme
`GirisLoglari` tablosuna yazılır. Öğrenci, belgesi Tamamlandı olmadığı sürece hesap bilgilerini panelden
aynı kurallarla düzeltebilir.

### 4. Öğrenci veri setini yükleme

Veri seti hesap oluşturmaz; yalnızca admin arayüzünde belgelerden okunan bilgilerle karşılaştırma için kullanılır
ve ayrı bir tabloda (`VeriSetiKayitlari`) tutulur.

1. Yönetici e-postası ve user-secrets'a girdiğiniz parola ile giriş yapın.
2. Admin panelinde **Veri Seti Yükle (CSV)** düğmesine tıklayın.
3. Öğrenci listesini seçip yükleyin (örnek: `ogrenciler.csv`). Sütunlar `;` ile ayrılır, ilk satır
   başlıktır: `eposta;tckimlikno;ogrencino;ad;soyad;dogumtarihi;uyruk;bolum;...`. Son sütun
   (`saglikyardimistatusu`) Ek-16'daki sağlık yardım statüsüdür ve 1-6 arası bir rakam olmalıdır.
   Veri setinde şifre sütunu yoktur; dosyada `parolaozeti` ya da `id` sütunu varsa okunmaz.
4. Aynı öğrenci no ile yeniden yüklenen satır kaydı günceller, yeni öğrenci no eklenir. Hatalı satırlar
   atlanır ve sayfada listelenir; örnek: `ogrenciler_hatali.csv`.

## Karşılaştırmalar

| Nerede | Belgeden okunanlar neyle karşılaştırılır | Sonucu |
|---|---|---|
| Öğrenci tarafı (kurallar) | Öğrencinin hesap bilgileri (4.3) ve Ek-16 yüklerken girdiği staj bilgileri: tarih aralığı, haftalık günler, firma adı, öğretim yılı, yurt dışı stajı ve ücret (E/H), mühendis sayısı | Belgenin durumunu belirler (Tamamlandı / Hatalı / İnceleniyor) |
| Admin tarafı | Admin'in yüklediği veri setindeki kayıt (öğrenci no, yoksa kimlik no ile eşleşen) | Listede "Uyuşuyor / N fark / Veri setinde bulunamadı", belge detayında alan alan tablo; belgenin durumunu değiştirmez |

Belge görüntüden (OCR) okunduysa 1-2 karakterlik fark hata sayılmaz, "elle kontrol gerekli" olarak gösterilir. El yazısı e-posta / telefon komşu hücreye taşmışsa ve kendi alanı boş ya da okunamadıysa, değer o hücreden alınır; raporda "komşu hücreden alındı" bilgi notu görünür.

Tamamlandı belgeyi öğrenci değiştiremez ve silemez. Admin belge detayında alanları düzeltebilir (düzeltmeler
öğrencinin panelinde görünür, kurallar yeniden çalışır, belge Tamamlandı kalır), kilidini açabilir ya da belgeyi silebilir.

Örnek Ek-16 belgeleri ve resmi Ek-17 şablonu `Ornekler/` klasöründedir.
