# İlan Takip Uygulaması - Kullanım Kılavuzu

## 🚀 Hızlı Başlangıç

### Gereksinimler
- ✅ .NET 8.0 SDK
- ✅ macOS / Linux / Windows
- ✅ Terminal / Command Prompt

### Kurulum (İlk Kez)

```bash
# 1. Proje dizinine git
cd /Users/atakanemre/GkCNTP

# 2. Tüm bağımlılıkları yükle
dotnet restore

# 3. Projeyi derle
dotnet build

# 4. Database'i oluştur (migration)
dotnet ef database update --project src/ListingMonitor.Infrastructure

# 5. Uygulamayı çalıştır
dotnet run --project src/ListingMonitor.UI
```

**İlk çalıştırmada ne olur:**
- ✅ Avalonia penceresi açılır
- ✅ 5 sekme görünür (Dashboard, Siteler, Kurallar, Ayarlar, Loglar)
- ✅ Header'da "Scheduler durduruldu" yazısı ve "▶️ Başlat" butonu
- ✅ Database bağlantısı otomatik yapılır

---

## 📱 Uygulama Arayüzü

### Ana Pencere

```
┌─────────────────────────────────────────────────────────┐
│ İlan Takip Sistemi          [Scheduler durduruldu] [▶️ Başlat] │
├─────────────────────────────────────────────────────────┤
│ [Dashboard] [Siteler] [Kurallar] [Ayarlar] [Loglar]    │
│                                                          │
│  (Seçili sekme içeriği burada görünür)                  │
│                                                          │
└─────────────────────────────────────────────────────────┘
```

---

## 📊 1. Dashboard Sekmesi

**Ne görürsünüz:**
- 4 istatistik kartı:
  - 🌐 Toplam Site
  - 🔔 Aktif Kural  
  - 📥 Bugün Bulunan İlan
  - 📧 Bugün Gönderilen Mail

**İlk açılışta:**
- Toplam Site: 3 (Microfon, Bursverenler, İlanburda)
- Diğer tümü: 0

**Scheduler başlatıldıktan sonra:**
- İlanlar bulunmaya başlar
- Sayılar güncellenir

---

## 🌐 2. Siteler Sekmesi

### Siteleri Görüntüleme

1. **"Siteler"** sekmesine tıklayın
2. **"Yenile"** butonuna basın
3. Tablo görünecek:

```
┌──────────────────────┬─────────────────────────────┬─────────┬──────┐
│ İsim                 │ URL                         │ Tip     │ Aktif│
├──────────────────────┼─────────────────────────────┼─────────┼──────┤
│ Microfon Burslar     │ https://microfon.co/...     │ Manual  │ ✓    │
│ Bursverenler.org     │ https://bursverenler.org... │ Manual  │ ✓    │
│ İlanburda.net        │ https://www.ilanburda.net/  │ Manual  │ ✓    │
└──────────────────────┴─────────────────────────────┴─────────┴──────┘
```

### Site Detayları

Her site için:
- ✅ İsim: Sitenin adı
- ✅ URL: Takip edilen sayfa
- ✅ Tip: Manual (XPath ile) veya Auto (hazır scraper)
- ✅ Aktif: Aktif mi pasif mi

---

## 🔔 3. Kurallar Sekmesi

### Alarm Kuralı Nedir?

Alarm kuralı, yeni bir ilan bulunduğunda hangi koşullarda mail gönderileceğini belirler.

**Örnek kural:**
```
Kural Adı: Burs Bildirimleri
Keywords: üniversite,scholarship,burs
Email: emre@example.com
Aktif: ✓
```

**Ne olur:**
1. Scheduler yeni ilan bulur
2. İlan başlığında "üniversite" veya "scholarship" kelimesi varsa
3. emre@example.com'a mail gönderilir

### Manuel Kural Ekleme (Geçici)

UI'de henüz ekleme formu yok. SQL ile ekleyin:

```bash
# Terminal'de
sqlite3 src/ListingMonitor.Infrastructure/listingmonitor.db

# SQLite Console'da
INSERT INTO AlertRules (
    Name, 
    SiteId, 
    Keywords, 
    EmailsToNotify, 
    IsActive, 
    CreatedAt
)
VALUES (
    'Burs Bildirimleri',
    1,
    'burs,scholarship,üniversite',
    'your-email@gmail.com',
    1,
    datetime('now')
);

.quit
```

**Kontrol:**
- Uygulamada "Kurallar" → "Yenile"
- 1 kural görünmeli

---

## ⚙️ 4. Ayarlar Sekmesi

### SMTP Email Ayarları

Mail bildirimleri için gerekli.

**Gmail için örnek:**
```
SMTP Host: smtp.gmail.com
Port: 587
Use StartTLS: ✓
Kullanıcı Adı: your-email@gmail.com
Şifre: your-app-password
From Email: your-email@gmail.com
Kontrol Aralığı: 10 dakika
```

> **Not:** Gmail için "App Password" kullanmalısınız:
> 1. Google Account → Security
> 2. 2-Step Verification açık olmalı
> 3. App Passwords → Create new
> 4. Oluşan 16 haneli şifreyi kullanın

### Ayarları Kaydetme

⚠️ **Şu anda sadece "Kontrol Aralığı" çalışıyor.**

SMTP ayarlarını manuel eklemeniz gerekiyor:

```bash
sqlite3 src/ListingMonitor.Infrastructure/listingmonitor.db

INSERT INTO AppSettings (Key, Value) VALUES 
('SmtpHost', 'smtp.gmail.com'),
('SmtpPort', '587'),
('SmtpUsername', 'your-email@gmail.com'),
('SmtpPassword', 'your-app-password'),
('FromEmail', 'your-email@gmail.com'),
('UseStartTls', 'true');

.quit
```

---

## ▶️ 5. Scheduler Başlatma

### Adım Adım

1. **Ayarlar** sekmesinde **Kontrol Aralığı** ayarlayın (örn: 1 dakika için hızlı test)
2. Header'daki **"▶️ Başlat"** butonuna tıklayın
3. Buton **"⏸️ Durdur"** olacak
4. Status: **"Scheduler çalışıyor (1 dk)"** yazacak

### Konsol Çıktısı

Terminal'de şöyle loglar göreceksiniz:

```
[17:25:00] 3 site kontrol ediliyor...
  → Microfon Burslar scraping başlatılıyor...
    78 ilan bulundu
    5 yeni ilan database'e kaydedildi
    
  → Bursverenler.org scraping başlatılıyor...
    5 ilan bulundu
    2 yeni ilan
    
  → İlanburda.net scraping başlatılıyor...
    242 ilan bulundu
    15 yeni ilan
    
[17:25:05] Alert rule kontrol ediliyor...
  → "Burs Bildirimleri" kuralı: 3 eşleşme
  ✉️  Mail gönderildi: emre@example.com
```

### Scheduler Durdurma

- **"⏸️ Durdur"** butonuna tıklayın
- Status: **"Scheduler durduruldu"** olacak

---

## 📧 6. Email Bildirimleri

### Email Formatı

Yeni ilan bulunduğunda gönderilen mail:

```
Konu: Yeni İlan Bulundu!

──────────────────────────────
Yeni İlan Bulundu!

Başlık: University Of Otago Scholarships 2025
Fiyat: - (burs için fiyat yok)
Kural: Burs Bildirimleri  
Link: https://microfon.co/scholarship/university-of-otago-scholarships-2025-103500

──────────────────────────────
```

### Test Mail Gönderimi

⚠️ **Şu anda aktif değil** ama manual test:

```bash
dotnet run --project tests/ScraperTest/ScraperTest.csproj
```

Bu komut scraper'ı test eder ama mail göndermez.

---

## 📋 7. Loglar Sekmesi

**Ne görünür:**
- Gönderilen tüm email logları
- Tarih, alıcı, durum (Success/Failed)
- Hata mesajı (varsa)

**Yenileme:**
- "Yenile" butonuna basın
- En son 100 log görünür

---

## 🔍 Database Yönetimi

### SQLite Veritabanı

**Konum:**
```
/Users/atakanemre/GkCNTP/src/ListingMonitor.Infrastructure/listingmonitor.db
```

### Tablolar

```
Sites              - Takip edilen siteler
SiteParserConfigs  - XPath seçicileri
Listings           - Bulunan ilanlar (cache)
AlertRules         - Kullanıcı kuralları
NotificationLogs   - Email logları
AppSettings        - Uygulama ayarları
```

### Yararlı Sorgular

```bash
# Terminal'de database'i aç
sqlite3 src/ListingMonitor.Infrastructure/listingmonitor.db

# Tüm siteleri listele
SELECT Id, Name, IsActive FROM Sites;

# Son bulunan 10 ilan
SELECT Title, Url, FirstSeenAt FROM Listings ORDER BY FirstSeenAt DESC LIMIT 10;

# Kuralları listele
SELECT Name, Keywords, EmailsToNotify FROM AlertRules WHERE IsActive = 1;

# Gönderilen mailler
SELECT SentAt, ToEmail, Status FROM NotificationLogs ORDER BY SentAt DESC LIMIT 20;

# Çıkış
.quit
```

---

## 🐛 Sorun Giderme

### Uygulama Açılmıyor

```bash
# Build hatalarını kontrol et
dotnet build

# Hata varsa kodları düzelt
dotnet clean
dotnet restore
dotnet build
```

### Siteler Görünmüyor

```bash
# Database'de kontrol et
sqlite3 src/ListingMonitor.Infrastructure/listingmonitor.db
SELECT * FROM Sites;
.quit

# Boşsa, yeniden ekle
sqlite3 src/ListingMonitor.Infrastructure/listingmonitor.db < add_sites.sql
```

### İlan Bulunmuyor

**Sebep 1:** Scheduler pasif
- ✅ "▶️ Başlat" butonuna tıklayın

**Sebep 2:** XPath hatalı
- Test: `dotnet run --project tests/ScraperTest/ScraperTest.csproj`
- 0 ilan buluyorsa XPath düzeltilmeli

**Sebep 3:** Site değişmiş
- Sitenin HTML yapısı değişmiş olabilir
- XPath'leri güncellemeniz gerekebilir

### Mail Gönderilmiyor

**Kontrol listesi:**
- [ ] SMTP ayarları database'de var mı?
- [ ] Gmail App Password kullanıyor musunuz?
- [ ] Alert rule aktif mi?
- [ ] Keywords eşleşiyor mu?
- [ ] Scheduler çalışıyor mu?

---

## 🎯 Gerçek Kullanım Senaryosu

### Hedef: Bursları Otomatik Takip Etmek

**1. İlk Kurulum (5 dk)**
```bash
cd /Users/atakanemre/GkCNTP
dotnet run --project src/ListingMonitor.UI
```

**2. SMTP Ayarla (2 dk)**
```bash
# Gmail app password al
# Database'e kaydet
sqlite3 src/ListingMonitor.Infrastructure/listingmonitor.db
# (yukarıdaki SQL'leri çalıştır)
```

**3. Kural Ekle (1 dk)**
```sql
INSERT INTO AlertRules (Name, Keywords, EmailsToNotify, IsActive, CreatedAt)
VALUES ('Burs Takip', 'burs,scholarship,eğitim', 'emre@gmail.com', 1, datetime('now'));
```

**4. Scheduler Başlat**
- UI'de "▶️ Başlat" butonuna tıkla
- Interval: 30 dakika

**5. Bekle ve İzle**
- Her 30 dakikada siteler kontrol edilir
- Yeni burs ilanı bulunursa mail gelir
- Dashboard'da istatistikler güncellenir

---

## 📱 Komutlar Özeti

```bash
# Uygulamayı çalıştır
dotnet run --project src/ListingMonitor.UI

# Test (scraper kontrolü)
dotnet run --project tests/ScraperTest/ScraperTest.csproj

# Database aç
sqlite3 src/ListingMonitor.Infrastructure/listingmonitor.db

# Yeniden build
dotnet clean && dotnet build

# Migration (database şeması güncellemesi)
dotnet ef database update --project src/ListingMonitor.Infrastructure
```

---

## 🎓 Sonuç

**Sistem tam çalışıyor!**

✅ Backend: Scraper, Database, Services  
✅ Frontend: UI, Navigation, Data Binding  
✅ Integration: Scheduler, Alert Rules  

**Eksik olanlar:**
- ⏳ Site/Rule ekleme UI formu (SQL ile yapılıyor)
- ⏳ Settings database kaydı (SQL ile yapılıyor)
- ⏳ Test mail butonu

**Kullanıma hazır:**
- ✅ 3 site takip ediyor
- ✅ Otomatik scraping çalışıyor
- ✅ Database kaydediyor
- ✅ UI görüntülüyor

**İyi kullanımlar! 🚀**
