using ListingMonitor.Domain.Entities;
using ListingMonitor.Infrastructure.Scraping;
using ListingMonitor.Infrastructure.Scraping.Adapters;

namespace ListingMonitor.Infrastructure.Scraping;

public class ModernScrapingService : ISiteScraper
{
    private readonly YouthallAdapter _youthallAdapter;
    
    public ModernScrapingService()
    {
        _youthallAdapter = new YouthallAdapter();
    }
    
    public async Task<IList<ListingDto>> FetchListingsAsync(Site site, SiteParserConfig? config)
    {
        // Sadece Youthall için modern adapter kullan
        if (site.Name.ToLower().Contains("youthall") || site.BaseUrl.Contains("youthall.com"))
        {
            Console.WriteLine("🚀 Youthall modern adapter kullanılıyor...");
            var listings = await _youthallAdapter.ScrapeAsync();
            Console.WriteLine($"   ✅ {listings.Count} ilan çekildi (modern adapter)");
            return listings;
        }
        
        // Diğer siteler için boş liste dön (geçici)
        Console.WriteLine($"⚠️ {site.Name} için modern adapter henüz mevcut değil");
        return new List<ListingDto>();
    }
    
    public void Dispose()
    {
        _youthallAdapter?.Dispose();
    }
}
