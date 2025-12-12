# Manuel Site Konfigürasyonları - Kullanım Kılavuzu

## Eklenen Siteler

3 site başarıyla database'e eklendi ve otomatik takip için yapılandırıldı:

### 1. Microfon Burslar
- **URL:** https://microfon.co/scholarship
- **Seçiciler (XPath):**
  - İlan kartı: `//div[contains(@class, "slick-slide")]//a[@class="styled-desk-title"]/ancestor::div[2]`
  - Başlık: `.//a[@class="styled-desk-title"]`
  - Link: `.//a[@class="styled-desk-title"]/@href`
  - Tarih: `.//div[contains(@class, "sc-bd9b1678-18")]/div[last()-1]`

### 2. Bursverenler.org
- **URL:** https://bursverenler.org/?lang=tr
- **Seçiciler (XPath):**
  - İlan kartı: `//h3[text()="Aktif Burslar"]/following-sibling::a`
  - Başlık: `.`
  - Link: `@href`

### 3. İlanburda.net
- **URL:** https://www.ilanburda.net/
- **Seçiciler (XPath):**
  - İlan kartı: `//h3[text()="Son İlanlar"]/following-sibling::a[contains(@href, "https://www.ilanburda.net/")]`
  - Başlık: `.`
  - Link: `@href`
  - Fiyat: `preceding-sibling::a[1]`

---

## Kullanım Adımları

### 1. Uygulamada Siteleri Görme

Çalışan uygulamada:
1. **"Siteler"** sekmesine git
2. **"Yenile"** butonuna tıkla
3. 3 site listede görünecek

### 2. Alarm Kuralı Oluşturma

**Dashboard** → **"▶️ Başlat"** butonuna tıkla VEYA Manuel ekle:

**Örnek Kural (Database ile):**
```sql
INSERT INTO AlertRules (
    Name, 
    SiteId, 
    Keywords, 
    MinPrice, 
    MaxPrice, 
    EmailsToNotify, 
    IsActive, 
    CreatedAt
)
VALUES (
    'Burs Bildirimleri',
    1,  -- Microfon Burslar
    'üniversite,yüksek lisans,doktora',
    NULL,
    NULL,
    'your-email@example.com',
    1,
    datetime('now')
);
```

### 3. Scheduler'ı Başlatma

1. **Ayarlar** → **Kontrol Aralığı** = 10 dakika
2. Header'da **"▶️ Başlat"** butonuna tıkla
3. Status: "Scheduler çalışıyor (10 dk)" olacak

**Konsol çıktısı:**
```
[16:45:00] 3 site kontrol ediliyor...
  → Microfon Burslar scraping başlatılıyor...
    12 ilan bulundu
    2 yeni ilan
```

---

## Test Etme

### Manuel Scraper Testi

Uygulamayı çalıştır, **"▶️ Başlat"** butonuna tıkla ve konsolu izle. Her 10 dakikada:
- 3 site otomatik kontrol edilir
- Yeni ilanlar database'e kaydedilir
- Eğer kural tanımlıysan, mail gönderilir

### Hızlı Test (1 dakika interval)

**Ayarlar** → **Kontrol Aralığı** = 1 → **"▶️ Başlat"**

---

## Sorun Giderme

### Site takip edilmiyor

**Çözüm:**
```sql
-- Sitelerin aktif olduğunu kontrol et
SELECT Id, Name, IsActive FROM Sites;

-- Pasifse aktif et
UPDATE Sites SET IsActive = 1 WHERE Id = 1;
```

### İlan bulunmuyor

**Sebep:** XPath seçiciler hatalı veya site HTML yapısı değişmiş.

**Kontrol:**
1. Browser'da siteyi aç
2. F12 → Console
3. `$x("//h3[text()='Son İlanlar']/following-sibling::a")` komutunu çalıştır
4. Sonuç dönüyorsa seçici doğru

---

## Gelişmiş Özellikler

### Site Bazlı İnterval

Bir sitenin daha sık kontrol edilmesi için:
```sql
UPDATE Sites 
SET CheckIntervalMinutes = 5  -- 5 dakikada bir
WHERE Name = 'Microfon Burslar';
```

### Şehir Filtreli Kural

```sql
INSERT INTO AlertRules (Name, Keywords, City, EmailsToNotify, IsActive, CreatedAt)
VALUES ('İstanbul İlanları', 'kiralık,satılık', 'İstanbul', 'email@example.com', 1, datetime('now'));
```

---

## Database Yapısı

Tüm veriler: `src/ListingMonitor.Infrastructure/listingmonitor.db`

**SQLite Studio** veya **DB Browser for SQLite** ile açıp manuel insert/update yapabilirsiniz.

**Örnek Sorgular:**
```sql
-- Son bulunan ilanlar
SELECT Title, Price, FirstSeenAt FROM Listings ORDER BY FirstSeenAt DESC LIMIT 10;

-- Gönderilen mailler
SELECT * FROM NotificationLogs ORDER BY SentAt DESC;
```

---

## Sonraki Adımlar

- [ ] UI'de Site CRUD dialog'ları ekle (şu an manuel SQL ile)
- [ ] UI'de Kural CRUD dialog'ları ekle
- [ ] Settings'i database'e kaydet (şu an sadece memory)
- [ ] Test mail gönderimi aktif et
