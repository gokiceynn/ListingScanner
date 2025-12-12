using System.Net.Http;
using HtmlAgilityPack;
using ListingMonitor.Infrastructure.Scraping;

namespace ListingMonitor.Infrastructure.Scraping.Adapters;

public class IlanburdaAdapter : ISiteAdapter
{
    private readonly HttpClient _httpClient;
    
    public string SourceName => "ilanburda";
    public string BaseUrl => "https://www.ilanburda.net/";

    public IlanburdaAdapter()
    {
        _httpClient = new HttpClient();
    }

    public async Task<List<ListingDto>> ScrapeAsync()
    {
        var listings = new List<ListingDto>();
        
        try
        {
            Console.WriteLine("🚀 İlanburda HttpClient scraping başlatılıyor...");
            
            // Önce 1. sayfayı kontrol et ve pagination sayısını bul
            var firstPageHtml = await _httpClient.GetStringAsync(BaseUrl);
            var totalPages = GetTotalPagesAsync(firstPageHtml);
            
            Console.WriteLine($"📄 İlanburda: Toplam {totalPages} sayfa bulundu");
            
            // Tüm sayfaları tara
            for (int page = 1; page <= totalPages; page++)
            {
                try
                {
                    var pageUrl = page == 1 ? BaseUrl : $"https://www.ilanburda.net/page/{page}/";
                    Console.WriteLine($"📖 Sayfa {page}/{totalPages} işleniyor...");
                    
                    var html = await _httpClient.GetStringAsync(pageUrl);
                    
                    var doc = new HtmlDocument();
                    doc.LoadHtml(html);
                    
                    // İş ilan kartlarını bul
                    var cards = doc.DocumentNode.SelectNodes("//div[contains(@class,'job-card')]");
                    
                    if (cards == null)
                    {
                        Console.WriteLine($"⚠️ Sayfa {page}: Hiç kart bulunamadı");
                        continue;
                    }
                    
                    Console.WriteLine($"   ✅ Sayfa {page}: {cards.Count} ilan bulundu");
                    
                    foreach (var card in cards)
                    {
                        try
                        {
                            var listing = ExtractListingFromCard(card);
                            if (listing != null)
                            {
                                listings.Add(listing);
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Kart işleme hatası: {ex.Message}");
                        }
                    }
                    
                    // Rate limiting
                    await Task.Delay(1000);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Sayfa {page} hatası: {ex.Message}");
                }
            }
            
            Console.WriteLine($"🎯 İlanburda tamamlandı: Toplam {listings.Count} ilan çekildi");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"İlanburda scraping hatası: {ex.Message}");
        }
        
        return listings;
    }
    
    private int GetTotalPagesAsync(string html)
    {
        try
        {
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            
            // Pagination linklerini bul
            var pageLinks = doc.DocumentNode.SelectNodes("//ul[contains(@class,'pagination')]//a");
            
            if (pageLinks == null)
                return 1;
            
            // Sayfa numaralarını extract et
            var pageNumbers = new List<int>();
            foreach (var link in pageLinks)
            {
                var href = link.GetAttributeValue("href", "");
                var match = System.Text.RegularExpressions.Regex.Match(href, @"/page/(\d+)/");
                if (match.Success && int.TryParse(match.Groups[1].Value, out int pageNum))
                {
                    pageNumbers.Add(pageNum);
                }
            }
            
            return pageNumbers.Any() ? pageNumbers.Max() : 1;
        }
        catch
        {
            return 1;
        }
    }
    
    private ListingDto? ExtractListingFromCard(HtmlNode card)
    {
        // Başlık
        var titleNode = card.SelectSingleNode(".//*[contains(@class,'job-title')]");
        var title = titleNode?.InnerText.Trim() ?? string.Empty;
        
        // Şirket
        var companyNode = card.SelectSingleNode(".//*[contains(@class,'company')]");
        var company = companyNode?.InnerText.Trim() ?? string.Empty;
        
        // Link
        var linkNode = card.SelectSingleNode(".//a");
        var href = linkNode?.GetAttributeValue("href", "") ?? string.Empty;
        
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(href))
            return null;
        
        // Ek bilgiler (konum, maaş)
        var details = new List<string>();
        var locationNode = card.SelectSingleNode(".//*[contains(@class,'location')]");
        var salaryNode = card.SelectSingleNode(".//*[contains(@class,'salary')]");
        
        if (locationNode != null)
        {
            details.Add(locationNode.InnerText.Trim());
        }
        if (salaryNode != null)
        {
            details.Add(salaryNode.InnerText.Trim());
        }
        
        var listing = new ListingDto
        {
            Source = SourceName,
            Title = title,
            Company = company,
            Url = "https://www.ilanburda.net/" + href.TrimStart('/'),
            ExternalId = GenerateExternalId(href),
            Description = string.Join(" | ", details),
            ListingType = "job"
        };
        
        return listing;
    }
    
    private string GenerateExternalId(string url)
    {
        return $"ilanburda_{url.GetHashCode()}";
    }
    
    public async Task<bool> IsAvailableAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync(BaseUrl);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
    
    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}
