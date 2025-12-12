using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ListingMonitor.Infrastructure;

public static class DatabaseInitializer
{
    public static void Initialize(string connectionString)
    {
        try
        {
            Console.WriteLine("🔧 Veritabanı tabloları oluşturuluyor...");
            
            using var connection = new SqliteConnection(connectionString);
            connection.Open();

            // Entity Framework migration'larını kullanarak tabloları oluştur
            var optionsBuilder = new DbContextOptionsBuilder<Data.AppDbContext>();
            optionsBuilder.UseSqlite(connectionString);
            
            using var context = new Data.AppDbContext(optionsBuilder.Options);
            context.Database.EnsureCreated();
            
            Console.WriteLine("✅ Veritabanı tabloları başarıyla oluşturuldu!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Veritabanı başlatma hatası: {ex.Message}");
            throw;
        }
    }
}


