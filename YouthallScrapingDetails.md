# 🌐 YOUTHALL SCRAPING DETAYLARI

## 📋 **XPath Yapısı**

### 🔍 **Ana Kart Seçici**
```xpath
//a[contains(@href, '/tr/') and .//img]
```
- **Açıklama**: `/tr/` içeren ve içinde img olan tüm linkler
- **Amaç**: İlan kartlarını bulmak

### 📄 **İlan Bilgileri**
```xpath
//a[contains(@href, '/tr/') and .//img]/@href
```
- **URL**: İlan linki

### 🖼️ **Görseller**
```xpath
//a[contains(@href, '/tr/') and .//img]//img[1]
```
- **Cover Image**: İlan görseli

```xpath
//a[contains(@href, '/tr/') and .//img]//img[2]
```
- **Logo Image**: Şirket logosu

### 📝 **Text İçerik**
```xpath
//a[contains(@href, '/tr/') and .//img]//text()[normalize-space()]
```
- **Text Nodes**: Tüm metin içerikleri
- **Sıralama**: [0] Şirket, [1] Başlık, [2+] Açıklama

## 🔧 **ExternalId Üretimi**
```csharp
private string GenerateExternalId(string url)
{
    var uri = new Uri(url.StartsWith("http") ? url : "https://www.youthall.com" + url);
    var path = uri.AbsolutePath + uri.Query;
    return $"youthall_{path.GetHashCode()}";
}
```

## 📊 **Sayfalama**
```xpath
//a[contains(@href, 'page=')]
```
- **Sayfa linkleri**: Sayfa numarasını bulmak

## 🎯 **Veri Yapısı**
```csharp
var listing = new ListingDto
{
    Source = "Youthall",
    Title = title,           // textNodes[1]
    Company = company,       // textNodes[0]
    Url = href,
    ExternalId = GenerateExternalId(href),
    Description = description, // textNodes[2+]
    ListingType = "job"
};
```

## 🔄 **Yeni Site Ekleme Şablonu**
Bu yapıyı kullanarak yeni siteler için:
1. **XPath'leri belirle**
2. **ExtractListingFromCard metodunu uyarla**
3. **GenerateExternalId metodunu özelleştir**
4. **BaseUrl'i ayarla**
