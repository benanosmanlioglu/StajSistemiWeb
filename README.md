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

### 3. Öğrenci veri setini yükleme

1. Yönetici e-postası ve user-secrets'a girdiğiniz parola ile giriş yapın.
2. Admin panelinde **Veri Seti Yükle (CSV)** düğmesine tıklayın.
3. Öğrenci listesini seçip yükleyin (örnek: `ogrenciler.csv`). Sütunlar `;` ile ayrılır, ilk satır
   başlıktır: `id;eposta;parolaozeti;tckimlikno;ogrencino;ad;soyad;...`. Son sütun
   (`saglikyardimistatusu`) Ek-16'daki sağlık yardım statüsüdür ve 1-6 arası bir rakam olmalıdır.
   Hatalı satırlar atlanır ve sayfada listelenir; örnek: `ogrenciler_hatali.csv`.
4. Öğrenciler öğrenci numarası ya da e-posta adresi ve CSV'deki parolalarıyla giriş yapar.

Örnek Ek-16 belgeleri ve resmi Ek-17 şablonu `Ornekler/` klasöründedir.
