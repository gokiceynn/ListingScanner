using ListingMonitor.Infrastructure.Scraping;

namespace ListingMonitor.Test;

public class ProgramMain
{
    public static void TestMethod(string[] args)
    {
        Console.WriteLine("🚀 Modern Playwright Scraping Test");
        Console.WriteLine("=====================================");
        
        await using var scraper = new ModernScraperService();
        
        try
        {
            // Site availability kontrolü
            Console.WriteLine("\n📡 Site availability kontrolü...");
            var availability = await scraper.CheckSitesAvailabilityAsync();
            
            foreach (var site in availability)
            {
                Console.WriteLine($"   {(site.Value ? "✅" : "❌")} {site.Key}");
            }
            
            // Tüm sitelerden çek
            Console.WriteLine("\n🕷️ Tüm sitelerden scraping başlatılıyor...");
            var allListings = await scraper.ScrapeAllSitesAsync();
            
            Console.WriteLine($"\n📊 Sonuçlar:");
            Console.WriteLine($"   Toplam {allListings.Count} ilan bulundu");
            
            // Site bazında grupla
            var groupedBySource = allListings.GroupBy(l => l.Source);
            
            foreach (var group in groupedBySource)
            {
                Console.WriteLine($"\n🏢 {group.Key.ToUpper()}:");
                Console.WriteLine($"   {group.Count()} ilan");
                
                // İlk 3 ilanı göster
                var sampleListings = group.Take(3);
                foreach (var listing in sampleListings)
                {
                    Console.WriteLine($"   • {listing.Title}");
                    Console.WriteLine($"     {listing.Company}");
                    Console.WriteLine($"     {listing.Url}");
                    if (!string.IsNullOrWhiteSpace(listing.Description))
                    {
                        Console.WriteLine($"     {listing.Description}");
                    }
                    Console.WriteLine();
                }
                
                if (group.Count() > 3)
                {
                    Console.WriteLine($"   ... ve {group.Count() - 3} ilan daha");
                }
            }
            
            // Test başarılı mı?
            if (allListings.Any())
            {
                Console.WriteLine("\n✅ Test BAŞARILI! Veriler doğru çekildi.");
            }
            else
            {
                Console.WriteLine("\n❌ Test BAŞARISIZ! Hiç veri çekilemedi.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n❌ Test sırasında hata: {ex.Message}");
            Console.WriteLine($"   Stack: {ex.StackTrace}");
        }
        
        Console.WriteLine("\nTest tamamlandı. Çıkmak için bir tuşa bas...");
        Console.ReadKey();
    }
}
