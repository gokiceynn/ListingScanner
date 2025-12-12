using System.Net.Http;
using HtmlAgilityPack;
using ListingMonitor.Infrastructure.Scraping;

namespace ListingMonitor.Infrastructure.Scraping.Adapters;

public class BursverenlerAdapter : ISiteAdapter
{
    private readonly HttpClient _httpClient;
    private const string BASE = "https://bursverenler.org";
    
    public string SourceName => "bursverenler";
    public string BaseUrl => $"{BASE}/?lang=tr";

    public BursverenlerAdapter()
    {
        _httpClient = new HttpClient();
    }

    public async Task<List<ListingDto>> ScrapeAsync()
    {
        var listings = new List<ListingDto>();
        
        try
        {
            Console.WriteLine("🚀 Bursverenler (Güncel DOM) scraping başlatılıyor...");
            
            var html = await _httpClient.GetStringAsync(BaseUrl);
            
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            
            // Güncel DOM: views-row class'ını içeren div'ler
            var cards = doc.DocumentNode.SelectNodes("//div[contains(@class,'views-row')]");
            
            if (cards == null)
            {
                Console.WriteLine("⚠️ Bursverenler: Hiç kart bulunamadı");
                return listings;
            }
            
            Console.WriteLine($"Bursverenler: {cards.Count} burs kartı bulundu");
            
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
                    Console.WriteLine($"Bursverenler kart işleme hatası: {ex.Message}");
                }
            }
            
            Console.WriteLine($"🎯 Bursverenler tamamlandı: Toplam {listings.Count} burs çekildi");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Bursverenler scraping hatası: {ex.Message}");
        }
        
        return listings;
    }
    
    private ListingDto? ExtractListingFromCard(HtmlNode card)
    {
        // Başlık - h3 içindeki a
        var titleNode = card.SelectSingleNode(".//h3/a");
        var title = titleNode?.InnerText.Trim() ?? string.Empty;
        
        // Kurum - field-name-field-burs-kurum class'ı
        var providerNode = card.SelectSingleNode(".//div[contains(@class,'field-name-field-burs-kurum')]");
        var company = providerNode?.InnerText.Trim() ?? string.Empty;
        
        // Link - h3 içindeki a'nın href'i
        var href = titleNode?.GetAttributeValue("href", "") ?? string.Empty;
        
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(href))
            return null;
        
        // Son başvuru tarihi - field-name-field-burs-donem
        var details = new List<string>();
        var deadlineNode = card.SelectSingleNode(".//div[contains(@class,'field-name-field-burs-donem')]");
        if (deadlineNode != null)
        {
            var deadlineText = deadlineNode.InnerText.Trim();
            if (!string.IsNullOrWhiteSpace(deadlineText))
            {
                details.Add(deadlineText);
            }
        }
        
        var listing = new ListingDto
        {
            Source = SourceName,
            Title = title,
            Company = company,
            Url = BASE + href,
            ExternalId = GenerateExternalId(href),
            Description = string.Join(" | ", details),
            ListingType = "scholarship"
        };
        
        return listing;
    }
    
    private string GenerateExternalId(string url)
    {
        return $"bursverenler_{url.GetHashCode()}";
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
