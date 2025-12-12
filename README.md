# ListingMonitor - İlan Takip Uygulaması

Cross-platform masaüstü uygulaması: web sitelerinden otomatik ilan takibi, özelleştirilebilir alarm kuralları ve SMTP mail bildirimleri.

## 🎯 Özellikler

- ✅ **Manuel Site Desteği**: Herhangi bir ilan sitesini HTML seçicileri ile tanımlayın (CSS veya XPath)
- ✅ **Otomatik Takip**: Belirlediğiniz aralıklarla otomatik scraping
- ✅ **Akıllı Alarm Kuralları**: Fiyat, anahtar kelime, şehir filtrelerine göre bildirim
- ✅ **Email Bildirimleri**: SMTP ile otomatik mail gönderimi
- ✅ **Duplicate Kontrolü**: Aynı ilan için tekrar bildirim gönderilmez
- ✅ **Cross-Platform**: macOS, Windows, Linux desteği

## 🛠️ Teknoloji Stack

- **.NET 8.0** - Cross-platform runtime
- **Avalonia UI** - Modern XAML-based UI framework
- **SQLite + EF Core** - Local database
- **HtmlAgilityPack** - HTML parsing
- **MailKit** - SMTP email client

## 📁 Proje Yapısı

```
ListingMonitor/
├── src/
│   ├── ListingMonitor.Domain/          # Entities & Enums
│   ├── ListingMonitor.Infrastructure/  # DbContext, Scraper, SMTP
│   ├── ListingMonitor.Application/     # Business Services
│   └── ListingMonitor.UI/              # Avalonia Desktop App
└── ListingMonitor.sln
```

## 🚀 Kurulum ve Çalıştırma

### Gereksinimler

- .NET 8.0 SDK veya üzeri
- macOS, Windows veya Linux

### Adımlar

1. **Projeyi klonlayın**
   ```bash
   git clone <repo-url>
   cd ListingMonitor
   ```

2. **Bağımlılıkları yükleyin**
   ```bash
   dotnet restore
   ```

3. **Database oluşturun**
   ```bash
   dotnet ef database update --project src/ListingMonitor.Infrastructure
   ```

4. **Uygulamayı çalıştırın**
   ```bash
   dotnet run --project src/ListingMonitor.UI
   ```

## 📖 Kullanım

### 1. SMTP Ayarları

İlk çalıştırmada **Ayarlar** sekmesinden SMTP bilgilerinizi girin:
- SMTP Host (örn: smtp.gmail.com)
- Port (genellikle 587)
- Kullanıcı adı ve şifre
- Gönderici mail adresi

**Test Mail** butonu ile bağlantıyı test edin.

### 2. Site Ekleme

**Siteler** sekmesinden yeni site ekleyin:

**Manuel Konfigürasyon:**
- Site adı ve URL'ini girin
- HTML seçicilerini tanımlayın:
  - **İlan Kartı Seçici** (örn: `//div[@class='listing-item']`)
  - **Başlık Seçici** (örn: `.//h3[@class='title']`)
  - **Fiyat Seçici** (örn: `.//span[@class='price']`)
  - **Link Seçici** (örn: `.//a[@class='detail-link']`)

> **Not**: HtmlAgilityPack CSS selector desteği sınırlıdır. XPath kullanmanız önerilir.

### 3. Alarm Kuralı Oluşturma

**Kurallar** sekmesinden yeni kural ekleyin:
- Kural adı
- Hedef site (veya tüm siteler)
- Anahtar kelimeler (virgülle ayrılmış)
- Min/Max fiyat aralığı
- Şehir filtresi
- Bildirim alacak mail adresleri

### 4. Otomatik Takibi Başlatma

**Dashboard**'dan:
- Global kontrol aralığını ayarlayın (dakika)
- **Takibi Başlat** butonuna tıklayın
- Yeni ilanlar otomatik bulunup mail olarak bildirilecektir

## 🏗️ Mimari

### Clean Architecture Katmanları

1. **Domain**: Entity sınıfları, business model
2. **Infrastructure**: Database, scraping, email servisleri
3. **Application**: Business logic, orchestration
4. **UI**: Avalonia MVVM views

### Veri Akışı

```
Scheduler → Sites → Scraper → Listings → AlertRules → Email → NotificationLog
```

## 🔧 Geliştirme

### Migration Oluşturma

```bash
cd src/ListingMonitor.Infrastructure
dotnet ef migrations add MigrationName
dotnet ef database update
```

### Build

```bash
dotnet build
```

### Test

```bash
dotnet test
```

## 📝 Örnek XPath Seçiciler

```xpath
# İlan listesi
//div[@class='listing-ad']

# Başlık
.//h3[@class='listing-title']/a/text()

# Fiyat
.//div[@class='listing-price']/text()

# Link
.//a[@class='listing-link']/@href

# İlan ID (URL'den)
.//a/@data-id
```

## 🤝 Katkıda Bulunma

1. Fork edin
2. Feature branch oluşturun (`git checkout -b feature/amazing-feature`)
3. Commit edin (`git commit -m 'Add amazing feature'`)
4. Push edin (`git push origin feature/amazing-feature`)
5. Pull Request açın

## 📄 Lisans

MIT License

## 🐛 Bilinen Sorunlar

- CSS selector desteği sınırlıdır, XPath kullanın
- İlan siteleri anti-scraping önlemleri kullanabilir
- Rate limiting için dikkatli olun

## 🚀 Gelecek Özellikler

- [ ] Sahibinden.com otomatik scraper
- [ ] Arabam.com otomatik scraper
- [ ] In-app web preview
- [ ] Database backup/restore
- [ ] Export to Excel
- [ ] Telegram bildirimleri
- [ ] Proxy desteği

## 📧 İletişim

Sorularınız için issue açabilirsiniz.
