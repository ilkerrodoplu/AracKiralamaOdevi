# Araç Kiralama Yönetim Sistemi — Güvenlik ve Geliştirme Raporu

**Proje:** `AracKiralamaOdevi` (Avalonia UI 12 / .NET 8 / SQLite)  
**Tarih:** 17.12.2026  
**Kapsam:** Mevcut kod tabanının güvenlik analizi, iyileştirme önerileri ve arayüz/işlevsellik geliştirme yol haritası.

---

## Yönetici Özeti

Uygulama; rol bazlı yetkilendirme (`Musteri`, `Personel`, `Yonetici`), tarih çakışması denetimi, teslim/iade iş akışı ve SQLite kalıcılığı açısından temiz bir temel üzerine kurulmuştur. Ancak mevcut haliyle:

1. **Güvenlik tarafında;** `.env` dosyasının derleme çıktısına kopyalanması, brute-force (kaba kuvvet) korumasının bulunmaması, veritabanının şifresiz saklanması, oturum/yetki kontrollerinin yalnızca bellek içi duruma dayanması ve dosya yükleme doğrulamalarının eksikliği gibi giderilmesi gereken noktalar tespit edilmiştir.
2. **Arayüz ve deneyim tarafında;** yalnızca varsayılan `FluentTheme` kullanılması ve ekranların ağırlıklı olarak düz tablo/metin listesi şeklinde kurgulanması uygulamanın fazla sade görünmesine yol açmaktadır.

Bu rapor, kod tabanındaki gerçek bulgulara dayanan güvenlik iyileştirmelerini ve projeyi görsel/işlevsel açıdan üst seviyeye taşıyacak geliştirmeleri öncelik sırasıyla sunar.

---

## Bölüm 1: Güvenlik Değerlendirmesi ve Öneriler

### 1.1. Mevcut Güçlü Yönler

Kod incelemesinde hâlihazırda doğru uygulanan güvenlik pratikleri şunlardır:

- **SQL Injection Koruması:** `Data/` altındaki tüm depolarda (`KullaniciDeposu`, `AracDeposu`, `KiralamaDeposu`, `RaporDeposu`) kullanıcı girdileri parametreli sorgularla (`$param`) bağlanmaktadır.
- **Tuzlu Parola Özetleme ve Sabit Zamanlı Karşılaştırma:** `Services/SifreServisi.cs` içinde 16 bayt rastgele tuz (`RandomNumberGenerator`), PBKDF2-HMAC-SHA256 ve zamanlama saldırılarına karşı `CryptographicOperations.FixedTimeEquals` kullanılmaktadır.
- **Servis Katmanında Temel Rol ve Sahiplik Denetimi:** `Services/KiralamaServisi.cs` ve `Services/YonetimServisi.cs` yalnızca arayüzde menü gizlemekle kalmayıp işlem öncesinde rol kontrolü yapmakta; müşterinin başka bir müşteriye ait kiralamayı iptal etmesini engellemektedir.
- **Giriş Ekranında Genel Hata Mesajı:** `ViewModels/GirisViewModel.cs` yanlış e-posta, yanlış parola ve pasif hesap durumlarında tek bir genel hata mesajı döndürmektedir.
- **İşlem Bütünlüğü ve Sürüm Kontrolü Hijyeni:** Teslim/iade kayıtları transaction içinde çalıştırılmakta, `PRAGMA foreign_keys = ON` açılmakta ve `.gitignore` ile `.env` ile `*.db` dosyaları repo dışında tutulmaktadır.

---

### 1.2. Tespit Edilen Riskler Özeti

| Öncelik | Bulgu | İlgili Dosyalar |
| :--- | :--- | :--- |
| **Kritik** | `.env` dosyasının `bin/` çıktı klasörüne otomatik kopyalanması ve düz metin admin parolası | `AracKiralama.csproj`, `Data/Veritabani.cs`, `.env.example` |
| **Yüksek** | Brute-force koruması / hesap kilitleme eksikliği ve giriş zamanlama farkı (timing side-channel) | `ViewModels/GirisViewModel.cs`, `Data/KullaniciDeposu.cs` |
| **Yüksek** | SQLite veritabanının şifresiz saklanması ve uygulama klasöründe durması | `Data/Veritabani.cs`, `Assets/arac.db` |
| **Yüksek** | Oturumun serbest değiştirilebilir olması, canlı yetki doğrulaması eksikliği ve doğrudan depo çağrıları | `Services/Oturum.cs`, `Services/YonetimServisi.cs`, `ViewModels/KullanicilarViewModel.cs` |
| **Orta** | PBKDF2 iterasyon sayısının OWASP güncel önerisinin altında olması ve sürümsüz hash formatı | `Services/SifreServisi.cs` |
| **Orta** | Parola politikasının zayıf kalması, girdi uzunluk sınırlarının olmaması ve kayıt numaralandırması | `Services/DogrulamaServisi.cs`, `ViewModels/KayitViewModel.cs` |
| **Orta** | Fotoğraf yüklemede boyut/uzantı kontrolü eksikliği ve yol geçişi (Path Traversal) riski | `ViewModels/AracFiloViewModel.cs`, `Models/Arac.cs` |
| **Orta** | Denetim günlüğü (Audit Log) eksikliği | `Data/`, `Services/` |
| **Orta** | Oturum zaman aşımı (Idle Timeout) ve bellek içi parola temizliği eksikliği | `Services/Oturum.cs`, `ViewModels/GirisViewModel.cs` |
| **Düşük-Orta** | Çakışma kontrolü ile yazma arasındaki yarış durumu (TOCTOU) ve eksik DB `CHECK` kısıtları | `Services/KiralamaServisi.cs`, `Assets/veritabani.sql` |
| **Düşük** | Ön sürüm (`pre1`) NuGet bağımlılığı ve ham istisna mesajlarının kullanıcıya yansıtılması | `AracKiralama.csproj`, `ViewModels/MainWindowViewModel.cs` |

---

### 1.3. Detaylı Güvenlik Bulguları ve Çözüm Önerileri

#### 1. `.env` Dosyasının Derleme Çıktısına Kopyalanması ve İlk Kurulum Güvenliği (Kritik)
- **Konum:** `AracKiralama.csproj` (satır 27-29), `Data/Veritabani.cs` (`IlkAdminiOlustur`, satır 69-104), `.env.example` (satır 6)
- **Sorun:**
  - `.csproj` dosyasındaki `<Content Include=".env"><CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory></Content>` tanımı, düz metin `ADMIN_SIFRE` içeren `.env` dosyasını her derleme ve yayın (`publish`) işleminde çıktı klasörüne kopyalar. Derlenmiş uygulama paylaşıldığında yönetici parolası açık metin olarak dağılır.
  - İlk yönetici hesabı oluşturulduktan sonra `.env` dosyası diskte kalmaya devam eder.
  - `.env.example` içinde doğrulamadan doğrudan geçebilen zayıf `Admin123` parolası örnek olarak verilmiştir.
- **Önerilen Çözüm:**
  - `.csproj` içindeki `.env` kopyalama bloğunu kaldırın.
  - İlk yönetici oluşturma için **İlk Kurulum Sihirbazı (First-Run Setup Ekranı)** ekleyin: Veritabanında hiç yönetici yoksa uygulama açılışta tek seferlik "Yönetici Hesabı Oluştur" ekranı açsın. Böylece düz metin parola hiçbir zaman diske yazılmaz.
  - Eğer `.env` yöntemi korunacaksa yalnızca geliştirme ortamında veya işletim sistemi ortam değişkenlerinden (`Environment.GetEnvironmentVariable`) okunmalı ve örnek dosyada `DEGISTIRIN_...` şeklinde geçersiz bir yer tutucu kullanılmalıdır.

#### 2. Kaba Kuvvet (Brute-Force) Koruması, Hesap Kilitleme ve Zamanlama Farkı (Yüksek)
- **Konum:** `ViewModels/GirisViewModel.cs` (satır 59-89), `Data/KullaniciDeposu.cs` (`Giris`, satır 62-88)
- **Sorun:**
  - Başarısız giriş denemeleri sınırlandırılmıyor; sınırsız hızda parola denenebilir.
  - `KullaniciDeposu.Giris` metodunda e-posta bulunmadığında (satır 73) veya hesap pasif olduğunda (satır 74) PBKDF2 çalıştırılmadan doğrudan `return null` dönülüyor. Kayıtlı bir aktif kullanıcı için PBKDF2 hesaplaması belirgin bir süre alırken kayıtsız hesapta anında yanıt verilmesi, zamanlama farkı üzerinden geçerli e-posta adreslerinin tespit edilmesine (account enumeration) kapı aralar.
- **Önerilen Çözüm:**
  - `Kullanicilar` tablosuna `BasarisizGirisSayisi` ve `KilitBitisTarihi` sütunları ekleyin. Ardışık örn. 5 başarısız denemede hesabı 15 dakika kilitleyin veya üstel bekleme (exponential backoff: 1 sn, 2 sn, 4 sn, 8 sn...) uygulayın.
  - Kullanıcı bulunmasa veya pasif olsa bile sabit bir sahte tuz/özet üzerinde PBKDF2 doğrulaması çalıştırarak tüm başarısız girişlerde yanıt süresini eşitleyin.

#### 3. Veritabanının Şifresiz Saklanması ve Dosya Konumu (Yüksek)
- **Konum:** `Data/Veritabani.cs` (satır 24-34), `Assets/arac.db`
- **Sorun:**
  - `Assets/arac.db` şifresiz standart bir SQLite dosyasıdır. Bilgisayara erişimi olan herhangi bir kullanıcı veritabanını harici bir araçla açarak tüm müşterilerin kişisel verilerini (Ad-Soyad, E-posta, Telefon — KVKK kapsamında kişisel veri) okuyabilir, fiyat/gelir kayıtlarını değiştirebilir veya kendi rolünü `Yonetici` yapabilir.
- **Önerilen Çözüm:**
  - **SQLCipher** (`SQLitePCLRaw.bundle_e_sqlcipher`) kullanarak veritabanını AES-256 ile şifreleyin (`Data Source=...;Password=...`).
  - Veritabanı şifreleme anahtarını kaynak koda gömmek yerine Windows'ta **DPAPI** (`System.Security.Cryptography.ProtectedData`) ile makine/kullanıcı bağlamında koruyun.
  - Veritabanı dosyasını uygulama/proje klasörü (`Assets/`) yerine `%LocalAppData%\AracKiralama` altına taşıyın ve NTFS erişim izinlerini (ACL) yalnızca aktif kullanıcı ile sınırlayın.

#### 4. Oturum Güvenliği, Canlı Yetki Kontrolü ve Katman Sınırları (Yüksek)
- **Konum:** `Services/Oturum.cs` (satır 7), `Services/KiralamaServisi.cs` (satır 20), `Services/YonetimServisi.cs` (satır 15, 128-188), `ViewModels/KullanicilarViewModel.cs` (satır 137)
- **Sorun:**
  - `Oturum.Aktif` özelliği `public static Kullanici? Aktif { get; set; }` olarak her yerden doğrudan değiştirilebilir durumdadır.
  - Yetki kontrolleri yalnızca giriş anında belleğe alınan `Oturum.Aktif.Rol` değerine bakar; oturum açıkken hesabın pasifleştirilmesi veya rolünün düşürülmesi mevcut oturumu etkilemez.
  - `YonetimServisi.PersonelKaldir` yalnızca `Rol.Personel` hesaplarını pasifleştirirken `PersonelAktiflestir` rol kontrolü yapmadan herhangi bir pasif hesabı aktifleştirebilmektedir. Ayrıca `RolAta`, son kalan başka bir yöneticinin rolünün düşürülmesini engellemez (sistem yöneticisiz kalabilir).
  - Okuma işlemleri (`KullaniciDeposu.Listele()`, `KiralamaDeposu.TumunuListele()`, `RaporDeposu`) servis katmanındaki yetki kontrolünü atlayarak doğrudan ViewModel üzerinden çağrılmaktadır.
- **Önerilen Çözüm:**
  - `Oturum` setter'ını `private` yapın; oturumu yalnızca kimlik doğrulaması yapan `OturumServisi` yönetsin.
  - Kritik işlemlerde oturumdaki kullanıcının veritabanında hâlâ `Aktif = 1` ve beklenen rolde olduğunu doğrulayın.
  - Tüm okuma işlemlerini de rol kontrollü servis metotları arkasından sunun.
  - Veritabanında en az bir aktif `Yonetici` kalmasını garanti eden iş kuralı ekleyin.

#### 5. Kriptografi Parametreleri ve Sürümlü Hash Biçimi (Orta)
- **Konum:** `Services/SifreServisi.cs` (satır 7)
- **Sorun:**
  - PBKDF2-HMAC-SHA256 için `100_000` iterasyon kullanılmaktadır. Güncel OWASP Parola Saklama Rehberi PBKDF2-HMAC-SHA256 için **en az 600.000 iterasyon** ya da bellek-yoğun (memory-hard) **Argon2id** önermektedir.
  - İterasyon sayısı ve algoritma bilgisi veritabanındaki özetle birlikte saklanmadığından ileride parametreler güçlendirildiğinde mevcut kullanıcıların girişleri bozulur.
- **Önerilen Çözüm:**
  - Hash değerini `v1$pbkdf2-sha256$600000$<tuz>$<ozet>` (veya `Argon2id`) formatında sürüm bilgisiyle saklayın.
  - Eski sürüm hash ile başarıyla giriş yapan kullanıcıların parolalarını arka planda şeffaf biçimde yeni sürüme yükseltin (transparent rehashing).

#### 6. Parola Politikası, Girdi Sınırları ve Kayıt Güvenliği (Orta)
- **Konum:** `Services/DogrulamaServisi.cs` (satır 60-73), `ViewModels/KayitViewModel.cs` (satır 89-93)
- **Sorun:**
  - Parolalar için maksimum uzunluk sınırı yoktur (çok uzun bir girdi PBKDF2 hesaplamasında CPU darboğazına / yerel DoS'a neden olabilir).
  - Özel karakter gereksinimi ve yaygın parola (`Admin123`, `Password1`, `123456Aa`) engellemesi bulunmamaktadır.
  - `AdSoyad`, `Eposta`, `Plaka`, `HasarNotu` gibi alanlarda karakter üst sınırı tanımlı değildir.
  - Kayıt ekranında `"Bu e-posta adresi zaten kayıtlı."` mesajı doğrudan hesap varlığını ifşa eder (masaüstü yerel uygulamada düşük riskli olsa da ağ/API mimarisinde kritik hale gelir).
- **Önerilen Çözüm:**
  - Parola için min 10-12 karakter (veya 8+ karakter + özel karakter) ve **maksimum 128 karakter** sınırı ekleyin; yaygın parola kara listesi kontrolü yapın.
  - Tüm form girdilerine üst karakter sınırları (`AdSoyad <= 100`, `Eposta <= 150`, `Plaka <= 20`, `HasarNotu <= 1000`) hem UI (`MaxLength`) hem servis katmanında ekleyin.

#### 7. Fotoğraf Yükleme ve Dosya Yolu Güvenliği (Orta)
- **Konum:** `ViewModels/AracFiloViewModel.cs` (`FotografAta`, satır 219-246), `Models/Arac.cs` (`Yukle`, satır 72-94)
- **Sorun:**
  - Seçilen fotoğrafın dosya boyutu kontrol edilmeden `File.Copy` ile kopyalanıp `new Bitmap(...)` ile belleğe açılmaktadır (dev boyutlu dosya veya pixel-flood / decompression bomb ile bellek taşması riski).
  - Dosya uzantısı beyaz listeye tabi tutulmadan `Path.GetExtension(kaynakYol)` ile hedef dosya adına eklenmektedir.
  - `Arac.Yukle` metodu veritabanından gelen `FotografYolu` değerinde mutlak yollara (`Path.IsPathRooted`) ve üst dizin geçişlerine (`..\..`) izin vermektedir (Path Traversal riski).
  - Fotoğraf değiştirildiğinde veya araç silindiğinde eski dosyalar diskte birikmektedir.
- **Önerilen Çözüm:**
  - Yükleme öncesi dosya boyutu sınırı (örn. maks 5 MB), uzantı beyaz listesi (`.jpg`, `.jpeg`, `.png`, `.webp`) ve dosya başlığı (magic bytes) kontrolü uygulayın.
  - Görseli güvenli bir çözünürlüğe yeniden ölçekleyip/kodlayarak (EXIF/GPS meta verilerini temizleyerek) kaydedin.
  - `Arac.Yukle` içinde `Path.GetFullPath` ile çözümlenen yolun kesinlikle `Assets\` klasörü altında başladığını doğrulayın; dışarı taşan yolları reddedin.

#### 8. Denetim İzi (Audit Logging) Eksikliği (Orta)
- **Konum:** Proje geneli (`Assets/veritabani.sql`, `Services/`)
- **Sorun:** Başarılı/başarısız girişler, rol değişiklikleri, personel pasifleştirme, araç silme, fiyat güncelleme ve talep onay/red işlemleri izlenmemektedir. Bir yetki kötüye kullanımı veya veri değişikliği yaşandığında geriye dönük inceleme yapılamaz.
- **Önerilen Çözüm:**
  - `DenetimKayitlari (Id, TarihSaat, KullaniciId, Islem, HedefTablo, HedefId, Aciklama, Basarili)` tablosu ekleyin.
  - Tüm güvenlik ve yönetim olaylarını bu tabloya yazın (parola ve kişisel sırları asla loglamadan) ve yöneticiye salt-okunur bir **Denetim Günlüğü** ekranı sunun.

#### 9. Oturum Zaman Aşımı ve Bellek Temizliği (Orta)
- **Konum:** `Services/Oturum.cs`, `ViewModels/GirisViewModel.cs`, `Views/KabukView.axaml`
- **Sorun:**
  - Ortak kullanılan bir ofis bilgisayarında açık unutulan personel/yönetici oturumu süresiz aktif kalır.
  - `GirisViewModel` içinde başarılı giriş sonrası `Sifre` alanı sıfırlanmadığı için parola string olarak bellekte gereğinden uzun süre tutulur.
- **Önerilen Çözüm:**
  - Belirli bir hareketsizlik süresi (örn. 15 dakika) sonunda otomatik çıkış veya yeniden parola isteyen **Ekran Kilidi** mekanizması ekleyin.
  - Giriş ve kayıt tamamlanır tamamlanmaz ViewModel'lerdeki `Sifre` / `SifreTekrar` alanlarını temizleyin.

#### 10. Eşzamanlılık (TOCTOU) ve Veritabanı Bütünlük Kısıtları (Düşük-Orta)
- **Konum:** `Services/KiralamaServisi.cs` (`TalepOlustur`, `Onayla`), `Assets/veritabani.sql`
- **Sorun:**
  - `KiralamaDeposu.Cakisiyor(...)` ile `Ekle`/`DurumGuncelle` ayrı bağlantılarda çalıştırılmaktadır; eşzamanlı iki işlemde çifte rezervasyon (race condition) oluşabilir.
  - `veritabani.sql` içinde `Rol`, `Araclar.Durum`, `Kiralamalar.Durum` ve `TeslimIade.Tur` kolonlarında `CHECK` kısıtları yoktur. Veritabanında beklenmeyen bir metin bulunursa `Enum.Parse` çağrıları uygulamayı çökertir.
- **Önerilen Çözüm:**
  - Çakışma kontrolü ve kayıt/güncelleme adımlarını tek bir `BEGIN IMMEDIATE` transaction içine alın; `PRAGMA journal_mode = WAL;` ve `PRAGMA busy_timeout = 5000;` yapılandırın.
  - Şemaya `CHECK (Rol IN ('Musteri','Personel','Yonetici'))` benzeri kısıtlar ekleyin ve kodda `Enum.TryParse` kullanın.

#### 11. Bağımlılık Güvenliği ve Hata Mesajı Hijyeni (Düşük)
- **Konum:** `AracKiralama.csproj` (satır 17), `ViewModels/MainWindowViewModel.cs` (satır 27-34)
- **Sorun:**
  - `SQLitePCLRaw.lib.e_sqlite3` paketinde ön sürüm (`3.53.4.1-pre1`) kullanılmaktadır.
  - Başlangıç hatalarında `ex.Message` doğrudan ekrana yansıtılmaktadır; bu durum iç dosya yollarını açığa çıkarabilir.
- **Önerilen Çözüm:**
  - Tüm NuGet paketlerinde kararlı (stable) sürümlere geçin ve `dotnet list package --vulnerable` komutunu düzenli kontrol listesine ekleyin.
  - Kullanıcıya yalnızca sade ve güvenli hata mesajları gösterin; teknik detayları ayrı bir hata günlüğüne yazın.

#### 12. Mimari Not — Gerçek Üretim / Çok Şubeli Kullanım İçin
Masaüstü uygulaması yerel bir SQLite dosyasına doğrudan bağlandığı sürece, cihazda yönetici yetkisi olan yerel bir kullanıcıya karşı güvenlik doğası gereği sınırlıdır. Sistem gerçek bir işletmede birden fazla bilgisayar/şube arasında kullanılacaksa:
- İş kuralları ve veritabanı erişimi **ASP.NET Core Web API** katmanına taşınmalı,
- Tüm iletişim **HTTPS (TLS 1.3)** üzerinden yapılmalı,
- Kimlik doğrulama **kısa ömürlü erişim belirteci (JWT) + yenileme belirteci (Refresh Token)** veya güvenli oturum çerezleriyle yönetilmeli,
- Veritabanı sunucu tarafında (PostgreSQL / SQL Server) en az yetki ilkesiyle (least privilege) çalıştırılmalıdır.

---

## Bölüm 2: Arayüz (UI/UX) ve İşlevsel Geliştirme Önerileri

### 2.1. Görsel Tasarım ve Arayüz Zenginleştirme

| Alan | İlgili Ekranlar | Önerilen İyileştirme |
| :--- | :--- | :--- |
| **Tema Sistemi & Koyu/Açık Mod** | `App.axaml`, `KabukView.axaml` | Ortak renk paleti, kart stilleri, yumuşak gölgeler, buton varyantları (`Birincil`, `Tehlike`, `İkincil`) içeren merkezi stil dosyası (`Styles.axaml`) ve menü altında tema anahtarı. |
| **Fotoğraflı Araç Kartları (Vitrin)** | `AracListeView.axaml` | Sadece düz `TableView` yerine araç fotoğrafı, fiyat etiketi, yakıt/vites rozetleri ve müsaitlik etiketi içeren kart ızgarası + isteğe bağlı *Kart / Tablo* görünüm anahtarı. |
| **İkonlar, Avatar ve Menü Sayaçları** | `KabukView.axaml` | Menü öğeleri ve aksiyon butonlarında vektör `PathIcon` ikonları, kullanıcı baş harfli avatar + renkli rol rozeti, bekleyen talep / geciken iade için menü içi sayısal rozet (`Talepler [3]`). |
| **Renkli Durum Rozetleri (Badges)** | `KiralamalarimView`, `TaleplerView`, `TeslimIadeView`, `AracFiloView` | `Beklemede`, `Onaylandı`, `Kirada`, `İade Edildi`, `Gecikmiş`, `Bakımda` metinlerinin yumuşak arka planlı yuvarlak etiketler halinde gösterilmesi. |
| **KPI Kartlı Günlük Özet** | `GunlukOzetView.axaml` | Düz metin listesi yerine üstte 4 büyük KPI kartı (*Bugün Teslim*, *Bugün İade*, *Teslim Bekleyen*, *Geciken İadeler*) ve altında kart/tablo detay görünümü. |
| **Gerçek Grafikler** | `RaporlarView.axaml` | Düz `ProgressBar` yerine `LiveChartsCore` / `ScottPlot` ile aylık gelir grafiği, kategori dağılımı pasta grafiği, filo doluluk göstergesi ve tarih aralığı filtresi. |
| **Modern Giriş / Kayıt Ekranı** | `GirisView.axaml`, `KayitView.axaml` | İki sütunlu (split-screen) tasarım: solda marka/görsel panel, sağda gölgeli kart formu, parola göster/gizle göz ikonu ve canlı parola gücü çubuğu. |
| **Toast Bildirimleri ve Boş Durumlar** | Tüm ekranlar | Form dibindeki düz kırmızı/yeşil metinler yerine ikonlu bildirim banner'ları veya geçici toast mesajları; boş listeler için ikonlu boş durum (empty state) tasarımları. |

---

### 2.2. İşlevsel Geliştirme Önerileri

1. **Ek Hizmet Paketleri ve Otomatik İndirimler:** Kiralama talebinde *Tam Kasko*, *Bebek Koltuğu*, *Ek Sürücü* gibi ek seçenekler ve 7+ gün kiralamalarda otomatik indirim + detaylı fiyat kırılımı.
2. **Gecikme Cezası ve Hasar Bedeli Hesabı:** İade tarihi geçen araçlarda geciken gün bazlı ceza hesabı ve varsa hasar ücretinin son fatura tutarına işlenmesi.
3. **Tarihe Göre Müsaitlik Filtresi ve Sıralama:** Müşterinin tarih aralığı girerek yalnızca o tarihlerde boş olan araçları görmesi; artan/azalan fiyat, model yılı ve kilometreye göre sıralama.
4. **Dışa Aktarma (CSV / Excel) ve PDF Makbuz/Sözleşme:** `RaporlarView` verilerinin CSV/Excel olarak dışa aktarılması; onaylanan/tamamlanan kiralamalar için yazdırılabilir PDF özet/sözleşme üretimi.
5. **Kullanıcı Profili ve Parola Değiştirme Ekranı:** Giriş yapan kullanıcının kendi telefon/ehliyet bilgilerini güncellemesi ve mevcut parolasını doğrulayarak yeni parola belirlemesi.
6. **Araç Bakım, Sigorta ve Muayene Takibi:** Bakım geçmişi, sonraki bakım km uyarısı, sigorta/muayene bitiş tarihi yaklaşınca yöneticiye bildirim ve araç bazlı geçmiş hasar notları ekranı.
7. **Görsel Müsaitlik Takvimi:** Dolu tarihlerin yalnızca metin olarak değil, araç detayında veya filo genelinde görsel takvim/zaman çizelgesi olarak gösterilmesi.

---

## Bölüm 3: Önerilen Uygulama Yol Haritası

### Faz 1 — Acil Güvenlik Sıkılaştırmaları
- `.csproj` dosyasından `.env` kopyalama kuralının kaldırılması ve İlk Kurulum Sihirbazı'na geçiş.
- Brute-force koruması (hesap kilitleme + sabit zamanlı giriş yanıtı).
- `SifreServisi` sürüm desteği + 600.000 iterasyon (veya Argon2id) ve güçlü parola politikası.
- Fotoğraf yükleme boyutu/uzantı/Path Traversal doğrulamaları.
- `Oturum` erişiminin kilitlenmesi, canlı DB yetki kontrolü ve `DenetimKayitlari` tablosu.

### Faz 2 — Görsel Modernizasyon ("Sadelikten Çıkış" Paketi)
- Merkezi stil/tema dosyası + Koyu/Açık mod geçişi.
- Vektör ikonlar, avatar, rol rozeti ve renkli durum etiketleri.
- Araçlar ekranına fotoğraflı kart vitrin görünümü.
- Günlük Özet için KPI kartları, Raporlar için grafik kütüphanesi entegrasyonu.
- Split-screen Giriş/Kayıt ekranı ve toast bildirimleri.

### Faz 3 — İşlevsel Derinlik ve İleri Güvenlik
- SQLCipher + DPAPI ile veritabanı şifreleme ve otomatik yedekleme.
- Oturum zaman aşımı / ekran kilidi.
- Ek paketler, gecikme cezası, profil/parola değiştirme, bakım takibi ve PDF/CSV dışa aktarma.
