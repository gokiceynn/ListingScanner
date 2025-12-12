using Microsoft.Playwright;
using ListingMonitor.Infrastructure.Scraping;

namespace ListingMonitor.Test;

public class SimpleTestMain
{
    public static void TestMethod(string[] args)
    {
        Console.WriteLine("🔍 DOM Structure Investigation");
        Console.WriteLine("================================");
        
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = false, // Görmek için
            SlowMo = 1000 // Yavaş çalışsın
        });
        
        var page = await browser.NewPageAsync();
        
        try
        {
            // Youthall'ı aç ve DOM'u incele
            Console.WriteLine("🌐 Youthall açılıyor...");
            await page.GotoAsync("https://www.youthall.com/tr/jobs/", new PageGotoOptions 
            { 
                WaitUntil = WaitUntilState.NetworkIdle,
                Timeout = 60000 
            });
            
            // Screenshot al
            await page.ScreenshotAsync(new PageScreenshotOptions { Path = "youthall.png" });
            
            // Tüm linkleri bul
            Console.WriteLine("\n🔗 Tüm linkler:");
            var allLinks = await page.QuerySelectorAllAsync("a");
            Console.WriteLine($"   Toplam {allLinks.Count} link bulundu");
            
            // Job içeren linkler
            var jobLinks = new List<string>();
            foreach (var link in allLinks)
            {
                var href = await link.GetAttributeAsync("href");
                var text = await link.TextContentAsync();
                
                if (!string.IsNullOrWhiteSpace(href) && 
                    !string.IsNullOrWhiteSpace(text) &&
                    href.Contains("/tr/"))
                {
                    jobLinks.Add($"{href} -> {text?.Trim()}");
                }
            }
            
            Console.WriteLine($"\n💼 Job linkleri ({jobLinks.Count}):");
            foreach (var jobLink in jobLinks.Take(10))
            {
                Console.WriteLine($"   {jobLink}");
            }
            
            if (jobLinks.Count > 10)
            {
                Console.WriteLine($"   ... ve {jobLinks.Count - 10} tane daha");
            }
            
            // DOM'u kaydet
            var html = await page.ContentAsync();
            await File.WriteAllTextAsync("youthall_dom.html", html);
            Console.WriteLine("\n💾 DOM 'youthall_dom.html' olarak kaydedildi");
            
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n❌ Hata: {ex.Message}");
            Console.WriteLine($"   {ex.StackTrace}");
        }
        finally
        {
            await browser.CloseAsync();
            playwright.Dispose();
        }
        
        Console.WriteLine("\nİnceleme tamamlandı. Tarayıcı kapatıldı.");
        Console.WriteLine("DOM'u ve screenshot'ı kontrol edip doğru XPath'i bulabiliriz.");
    }
}
