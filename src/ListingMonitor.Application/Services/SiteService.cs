using ListingMonitor.Domain.Entities;
using ListingMonitor.Infrastructure.Data;
using ListingMonitor.Infrastructure.Scraping;
using Microsoft.EntityFrameworkCore;

namespace ListingMonitor.Application.Services;

public class SiteService
{
    private readonly AppDbContext _context;

    public SiteService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Site>> GetAllSitesAsync()
    {
        return await _context.Sites
            .Include(s => s.ParserConfig)
            .ToListAsync();
    }

    public async Task AddSiteAsync(Site site)
    {
        _context.Sites.Add(site);
        await _context.SaveChangesAsync();
    }

    public async Task<Site?> GetSiteByIdAsync(int id)
    {
        return await _context.Sites
            .Include(s => s.ParserConfig)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<Site> CreateSiteAsync(Site site)
    {
        _context.Sites.Add(site);
        await _context.SaveChangesAsync();
        return site;
    }

    public async Task UpdateSiteAsync(Site site)
    {
        site.UpdatedAt = DateTime.UtcNow;
        _context.Sites.Update(site);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteSiteAsync(int id)
    {
        var site = await _context.Sites.FindAsync(id);
        if (site != null)
        {
            _context.Sites.Remove(site);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<List<Site>> GetActiveSitesAsync()
    {
        return await _context.Sites
            .Include(s => s.ParserConfig)
            .Where(s => s.IsActive)
            .ToListAsync();
    }

    public async Task<List<Listing>> ScrapeSiteAsync(int siteId)
    {
        try
        {
            // Site bilgilerini al
            var site = await _context.Sites
                .Include(s => s.ParserConfig)
                .FirstOrDefaultAsync(s => s.Id == siteId);
            
            if (site == null)
            {
                throw new Exception($"Site bulunamadı: ID={siteId}");
            }

            // Şimdilik boş liste döndür - scraper implementasyonu sonra yapılacak
            Console.WriteLine($"🔄 {site.Name} için scraping başlatıldı ( henüz implementasyon yok)");
            
            return new List<Listing>();
        }
        catch (Exception ex)
        {
            throw new Exception($"Scraping hatası: {ex.Message}", ex);
        }
    }
}
