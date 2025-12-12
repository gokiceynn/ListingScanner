using System.Net.Http;
using HtmlAgilityPack;
using ListingMonitor.Infrastructure.Scraping;

namespace ListingMonitor.Infrastructure.Scraping.Adapters;

public class MicrofonAdapter : ISiteAdapter
{
    private readonly HttpClient _httpClient;
    private const string BASE = "https://microfon.co";
    
    public string SourceName => "microfon";
    public string BaseUrl => $"{BASE}/scholarship";

    public MicrofonAdapter()
    {
        _httpClient = new HttpClient();
    }

    public async Task<List<ListingDto>> ScrapeAsync()
    {
        var listings = new List<ListingDto>();
        
        try
        {
            Console.WriteLine("🚀 Microfon (Güncel DOM) scraping başlatılıyor...");
            
            var html = await _httpClient.GetStringAsync(BaseUrl);
            
            var doc = new HtmlDocument();
            doc.LoadHtml(html);
            
            // Güncel DOM: ScholarshipCard class'ını içeren a elementleri
            var cards = doc.DocumentNode.SelectNodes("//a[contains(@class,'ScholarshipCard')]");
            
            if (cards == null)
            {
                Console.WriteLine("⚠️ Microfon: Hiç kart bulunamadı");
                return listings;
            }
            
            Console.WriteLine($"Microfon: {cards.Count} burs kartı bulundu");
            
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
                    Console.WriteLine($"Microfon kart işleme hatası: {ex.Message}");
                }
            }
            
            Console.WriteLine($"🎯 Microfon tamamlandı: Toplam {listings.Count} burs çekildi");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Microfon scraping hatası: {ex.Message}");
        }
        
        return listings;
    }
    
    private ListingDto? ExtractListingFromCard(HtmlNode card)
    {
        // Başlık - h3 içinde
        var titleNode = card.SelectSingleNode(".//h3");
        var title = titleNode?.InnerText.Trim() ?? string.Empty;
        
        // Kurum - provider class'ı içeren p
        var providerNode = card.SelectSingleNode(".//p[contains(@class,'provider')]");
        var company = providerNode?.InnerText.Trim() ?? string.Empty;
        
        // Link
        var href = card.GetAttributeValue("href", "") ?? string.Empty;
        
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(href))
            return null;
        
        // Ek bilgiler - bottom div içindeki span'ler
        var bottomDiv = card.SelectSingleNode(".//div[contains(@class,'bottom')]");
        var details = new List<string>();
        
        if (bottomDiv != null)
        {
            var spans = bottomDiv.SelectNodes(".//span");
            if (spans != null)
            {
                foreach (var span in spans.Take(2)) // Son başvuru + Miktar
                {
                    var text = span.InnerText.Trim();
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        details.Add(text);
                    }
                }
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
        return $"microfon_{url.GetHashCode()}";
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
