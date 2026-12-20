# Movibe

**BM201 İleri Programlama** dersi kapsamında geliştirilen **Movibe**; kullanıcıların TMDB üzerinden film arayabildiği, filmleri 1–5 arasında puanlayabildiği, birden fazla kişisel izleme listesi oluşturabildiği, ML.NET destekli kişiselleştirilmiş film önerileri alabildiği ve arkadaşlarıyla kısa notlu film tavsiyeleri paylaşabildiği bir **Android mobil uygulaması (`.NET MAUI`)** ve **ASP.NET Core Web API** projesidir.

---

## Ekip ve Modül Dağılımı

| Ekip Üyesi | Sorumlu Modül |
| :--- | :--- |
| **Raziye Özge Özcan** | Hesap, JWT Kimlik Doğrulama, Profil, Tür Tercihleri, Avatarlar ve Logo |
| **Sümeyra Duyar** | TMDB Film Arama/Detay, 1–5 Puanlama ve Çoklu İzleme Listeleri |
| **Sude Temizel** | ML.NET Öneri Sistemi, Kişiselleştirilmiş Öneriler ve Ana Sayfa |
| **Nihan Dilşah Tuğral** | Sosyal Sistem (Arkadaşlık, Engelleme, Film Tavsiyeleri) ve xUnit Test Altyapısı |

---

## Teknolojiler ve Proje Yapısı

* **Framework:** `.NET 10.0` (`net10.0`, `net10.0-android`)
* **Mobil:** C# + `.NET MAUI` (14 ekran, 5 sekmeli `AppShell`)
* **Backend:** `ASP.NET Core Web API`, `JWT Bearer`, `IMemoryCache`
* **Veritabanı:** `PostgreSQL` + `Entity Framework Core (Npgsql)` (8 tablo, 5 migration)
* **Öneri Sistemi:** `ML.NET` (`Microsoft.ML`, `Microsoft.ML.Recommender`)
* **Dış Servis:** `TMDB API v3` (`tr-TR`)
* **Test:** `xUnit` + `EF Core InMemory` (19 otomatik test)

```text
Movibe.Mobile/
├── Movibe.Mobile.slnx     # Çözüm dosyası
├── Movibe.Shared/         # Ortak DTO ve Enum modelleri
├── Movibe.Api/            # ASP.NET Core Web API, EF Core, TMDB ve ML.NET servisleri
├── Movibe.Mobile/         # .NET MAUI Android mobil uygulaması
└── Movibe.Tests/          # Sosyal Sistem xUnit otomatik test projesi
```

---

## Kurulum ve Çalıştırma

### 1. Gereksinimler
* `.NET 10.0 SDK` (MAUI Android workload dahil)
* `PostgreSQL`
* `EF Core CLI` (`dotnet tool install --global dotnet-ef`)
* Geçerli bir **TMDB Read Access Token**

### 2. Gizli Ayarları (`user-secrets`) Tanımlayın
Veritabanı bağlantısı, TMDB erişim anahtarı ve JWT imza anahtarı repoda tutulmaz; `Movibe.Api` için yerel `user-secrets` ile tanımlanır:

```bash
dotnet user-secrets set "ConnectionStrings:MovibeDb" "Host=localhost;Port=5432;Database=movibe;Username=postgres;Password=SIFRENIZ" --project Movibe.Mobile/Movibe.Api
dotnet user-secrets set "Tmdb:ReadAccessToken" "TMDB_TOKENINIZ" --project Movibe.Mobile/Movibe.Api
dotnet user-secrets set "Jwt:Key" "EnAz32KarakterlikGuvenliBirJwtAnahtari!" --project Movibe.Mobile/Movibe.Api
```

### 3. Veritabanını Oluşturun ve API'yi Başlatın
```bash
dotnet ef database update --project Movibe.Mobile/Movibe.Api
dotnet run --project Movibe.Mobile/Movibe.Api --launch-profile http
```
API varsayılan olarak `http://localhost:5103` adresinde çalışır (Android emülatör `http://10.0.2.2:5103/` üzerinden bağlanır).

### 4. Testleri ve Mobil Derlemeyi Çalıştırın
```bash
# xUnit testleri (19/19)
dotnet test Movibe.Mobile/Movibe.Tests/Movibe.Tests.csproj

# Android mobil derlemesi
dotnet build Movibe.Mobile/Movibe.Mobile/Movibe.Mobile.csproj -f net10.0-android
```
