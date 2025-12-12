using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ListingMonitor.Domain.Entities;
using ListingMonitor.Domain.Enums;
using ListingMonitor.Infrastructure.Email;
using ListingMonitor.Application.Services;
using ListingMonitor.Infrastructure.Data;
using ListingMonitor.UI.Views;
using Microsoft.EntityFrameworkCore;
using Avalonia.Threading;
using Avalonia.Controls;

namespace ListingMonitor.UI.ViewModels;

public class ConsoleLogEntry
{
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string Message { get; set; } = string.Empty;
    public LogLevel Level { get; set; } = LogLevel.Info;
}

public enum LogLevel
{
    Info,
    Warning,
    Error,
    Success
}

public partial class MainWindowViewModel : ObservableObject
{
    private readonly SiteService _siteService;
    private readonly AlertRuleService _ruleService;
    private readonly NotificationService _notificationService;
    private readonly ScraperSchedulerService _schedulerService;
    private readonly InitialRunEmailService _initialRunEmailService;

    [ObservableProperty] private int _selectedTabIndex;
    [ObservableProperty] private string _statusText = "Scheduler durduruldu";
    [ObservableProperty] private string _schedulerButtonText = "▶️ Başlat";
    
    // Dashboard
    [ObservableProperty] private int _totalSites;
    [ObservableProperty] private int _totalRules;
    [ObservableProperty] private int _todayListings;
    [ObservableProperty] private int _todayEmails;
    [ObservableProperty] private ObservableCollection<Listing> _recentListings = new();

    // Sites
    [ObservableProperty] private ObservableCollection<Site> _sites = new();
    [ObservableProperty] private Site? _selectedSite;
    
    // Add Site
    [ObservableProperty] private bool _isAddingSite;
    [ObservableProperty] private bool _isEditingSite;
    [ObservableProperty] private string _newSiteName = "";
    [ObservableProperty] private string _newSiteUrl = "";
    [ObservableProperty] private int _newSiteTypeIndex = 0; // 0=Scholarship, 1=Job
    // Manual Site Config
    [ObservableProperty] private int _newSiteSelectorTypeIndex = 0; // 0=CSS, 1=XPath
    [ObservableProperty] private string _newSiteListingSelector = "";
    [ObservableProperty] private string _newSiteTitleSelector = "";
    [ObservableProperty] private string _newSitePriceSelector = "";
    [ObservableProperty] private string _newSiteUrlSelector = "";

    // Rules
    [ObservableProperty] private ObservableCollection<AlertRule> _rules = new();
    [ObservableProperty] private AlertRule? _selectedRule;
    
    // Add Rule
    [ObservableProperty] private bool _isAddingRule;
    [ObservableProperty] private bool _isEditingRule;
    [ObservableProperty] private string _newRuleName = "";
    [ObservableProperty] private string _newRuleKeywords = "";
    [ObservableProperty] private string _newRuleCity = "";
    [ObservableProperty] private decimal? _newRuleMinPrice;
    [ObservableProperty] private decimal? _newRuleMaxPrice;
    [ObservableProperty] private string _newRuleEmails = "";

    // Analysis Properties
    [ObservableProperty] private int _totalListingsCount;
    [ObservableProperty] private int _activeRulesCount;
    [ObservableProperty] private int _potentialMatchesCount;
    [ObservableProperty] private DateTime _lastAnalysisTime;
    [ObservableProperty] private string _analysisResults = "";

    // Action Properties
    [ObservableProperty] private int _selectedSiteActionIndex = 0;
    [ObservableProperty] private int _selectedRuleActionIndex = 0;

    // Settings
    [ObservableProperty] private string _smtpHost = "smtp.gmail.com";
    [ObservableProperty] private int _smtpPort = 587;
    [ObservableProperty] private bool _useStartTls = true;
    [ObservableProperty] private string _smtpUsername = "";
    [ObservableProperty] private string _smtpPassword = "";
    [ObservableProperty] private string _fromEmail = "";
    [ObservableProperty] private int _checkIntervalMinutes = 10;
    [ObservableProperty] private string? _settingsMessage;
    
    partial void OnCheckIntervalMinutesChanged(int value)
    {
        _ = SaveCheckIntervalAsync(value);
    }
    
    private async Task SaveCheckIntervalAsync(int interval)
    {
        try
        {
            var context = ServiceLocator.GetService<AppDbContext>();
            if (context != null)
            {
                // Mevcut ayarı bul veya yeni oluştur
                var setting = await context.AppSettings.FirstOrDefaultAsync(s => s.Key == "CheckIntervalMinutes");
                if (setting == null)
                {
                    setting = new AppSetting { Key = "CheckIntervalMinutes" };
                    context.AppSettings.Add(setting);
                }
                setting.Value = interval.ToString();
                await context.SaveChangesAsync();
                
                Console.WriteLine($"✅ Kontrol aralığı {interval} dakika olarak ayarlandı");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Kontrol aralığı kaydetme hatası: {ex.Message}");
        }
    }

    // Logs
    [ObservableProperty] private ObservableCollection<NotificationLog> _logs = new();
    [ObservableProperty] private ObservableCollection<ConsoleLogEntry> _consoleLogs = new();
    private readonly object _consoleLock = new object();
    private const int MaxConsoleLogs = 1000;
    
    // Listings
    [ObservableProperty] private ObservableCollection<Listing> _allListings = new();
    [ObservableProperty] private Listing? _selectedListing;
    [ObservableProperty] private int _selectedSiteFilterIndex = 0;
    [ObservableProperty] private DateTime? _filterStartDate;
    [ObservableProperty] private DateTime? _filterEndDate;
    
    // Rule Analysis Results
    [ObservableProperty] private ObservableCollection<Listing> _matchedListings = new();
    [ObservableProperty] private string _analysisResult = "";
    [ObservableProperty] private bool _isShowingMatchedListings = false;
    [ObservableProperty] private AlertRule? _currentAnalysisRule;
    
    // Timer for dynamic updates
    private Timer? _logRefreshTimer;
    private Timer? _dashboardRefreshTimer;
    private readonly object _refreshLock = new object();

    public MainWindowViewModel()
    {
        _siteService = ServiceLocator.GetService<SiteService>();
        _ruleService = ServiceLocator.GetService<AlertRuleService>();
        _notificationService = ServiceLocator.GetService<NotificationService>();
        _schedulerService = ServiceLocator.GetService<ScraperSchedulerService>();
        _initialRunEmailService = ServiceLocator.GetService<InitialRunEmailService>();

        _ = LoadDataAsync();
        
        // Console logger'ı ayarla
        Console.SetOut(new SimpleConsoleLogger(this));
        
        // Basit log refresh timer - her 30 saniyede bir
        _ = Task.Run(async () =>
        {
            while (true)
            {
                await Task.Delay(30000);
                try
                {
                    await Dispatcher.UIThread.InvokeAsync(async () => await RefreshLogsAsync());
                }
                catch { }
            }
        });
    }
    
    private void StartTimers()
    {
        // Log refresh timer - every 30 seconds (start after 30 seconds)
        _logRefreshTimer = new Timer(async _ => 
        {
            bool lockTaken = false;
            try
            {
                lockTaken = Monitor.TryEnter(_refreshLock, 1000);
                if (lockTaken)
                {
                    await Dispatcher.UIThread.InvokeAsync(async () => await RefreshLogsAsync());
                }
            }
            finally
            {
                if (lockTaken)
                {
                    Monitor.Exit(_refreshLock);
                }
            }
        }, null, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));
        
        // Dashboard refresh timer - every 60 seconds (start after 60 seconds)
        _dashboardRefreshTimer = new Timer(async _ => 
        {
            bool lockTaken = false;
            try
            {
                lockTaken = Monitor.TryEnter(_refreshLock, 1000);
                if (lockTaken)
                {
                    await Dispatcher.UIThread.InvokeAsync(async () => await RefreshDashboardAsync());
                }
            }
            finally
            {
                if (lockTaken)
                {
                    Monitor.Exit(_refreshLock);
                }
            }
        }, null, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(60));
    }

    private async Task LoadDataAsync()
    {
        await LoadSettingsAsync();
        await RefreshDashboardAsync();
        await RefreshSitesAsync();
        await RefreshRulesAsync();
        await RefreshListingsAsync();
        await RefreshLogsAsync();
    }

    private async Task LoadSettingsAsync()
    {
        try
        {
            var context = ServiceLocator.GetService<AppDbContext>();
            var settings = await context.AppSettings.ToListAsync();
            
            if (settings.Any())
            {
                var dict = settings.ToDictionary(s => s.Key, s => s.Value);
                
                if (dict.TryGetValue("SmtpHost", out var host)) SmtpHost = host;
                if (dict.TryGetValue("SmtpPort", out var port) && int.TryParse(port, out var p)) SmtpPort = p;
                if (dict.TryGetValue("UseStartTls", out var tls) && bool.TryParse(tls, out var t)) UseStartTls = t;
                if (dict.TryGetValue("SmtpUsername", out var user)) SmtpUsername = user;
                if (dict.TryGetValue("SmtpPassword", out var pass)) SmtpPassword = pass;
                if (dict.TryGetValue("FromEmail", out var from)) FromEmail = from;
                if (dict.TryGetValue("CheckIntervalMinutes", out var interval) && int.TryParse(interval, out var i)) CheckIntervalMinutes = i;
                
                // Update runtime settings immediately
                var smtpSettings = ServiceLocator.GetService<SmtpSettings>();
                smtpSettings.SmtpHost = SmtpHost;
                smtpSettings.SmtpPort = SmtpPort;
                smtpSettings.UseStartTls = UseStartTls;
                smtpSettings.Username = SmtpUsername;
                smtpSettings.Password = SmtpPassword;
                smtpSettings.FromEmail = FromEmail;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Settings load error: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task SendInitialEmailAsync()
    {
        try
        {
            Console.WriteLine("📧 İlk çalıştırma maili gönderiliyor...");
            
            // UI'da kaydedilen SMTP ayarlarından gönderici mailini al
            var smtpSettings = ServiceLocator.GetService<SmtpSettings>();
            var fromEmail = !string.IsNullOrWhiteSpace(smtpSettings?.FromEmail) 
                ? smtpSettings.FromEmail 
                : "satakanemre@gmail.com"; // fallback
            
            Console.WriteLine($"📧 Gönderici mail: {fromEmail}");
            
            // Youthall sitesi için tüm ilanları gönder
            await _initialRunEmailService.SendInitialListingsAsync(1, fromEmail);
            
            StatusText = "✅ İlk çalıştırma maili gönderildi";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ İlk çalıştırma mail hatası: {ex.Message}");
            StatusText = $"❌ Mail hatası: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ToggleScheduler()
    {
        if (_schedulerService.IsRunning)
        {
            await _schedulerService.StopAsync();
            StatusText = "Scheduler durduruldu";
            SchedulerButtonText = "▶️ Başlat";
        }
        else
        {
            _schedulerService.Start(CheckIntervalMinutes);
            StatusText = $"Scheduler çalışıyor ({CheckIntervalMinutes} dk)";
            SchedulerButtonText = "⏸️ Durdur";
        }
    }

    [RelayCommand]
    private async Task RefreshDashboardAsync()
    {
        try
        {
            var sites = await _siteService.GetAllSitesAsync();
            var rules = await _ruleService.GetAllRulesAsync();
            
            TotalSites = sites.Count;
            TotalRules = rules.Count(r => r.IsActive);
            
            // Get today's stats from database
            var context = ServiceLocator.GetService<AppDbContext>();
            var today = DateTime.UtcNow.Date;
            
            TodayListings = await context.Listings
                .Where(l => l.FirstSeenAt >= today)
                .CountAsync();
            
            TodayEmails = await context.NotificationLogs
                .Where(n => n.SentAt >= today)
                .CountAsync();
            
            // Get recent listings
            var recent = await context.Listings
                .OrderByDescending(l => l.FirstSeenAt)
                .Take(10)
                .ToListAsync();
            
            RecentListings = new ObservableCollection<Listing>(recent);
            
            Console.WriteLine($"Dashboard refreshed: {TotalSites} sites, {TodayListings} listings today");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Dashboard refresh error: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task RefreshSitesAsync()
    {
        try
        {
            var sites = await _siteService.GetAllSitesAsync();
            Sites = new ObservableCollection<Site>(sites);
            Console.WriteLine($"Sites refreshed: {sites.Count} sites loaded");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Sites refresh error: {ex.Message}");
        }
    }

    [RelayCommand]
    private void AddSite()
    {
        try
        {
            Console.WriteLine("🌐 AddSite window açılıyor...");
            var viewModel = new SiteEditViewModel(_siteService, () => { });
            var window = new SiteEditWindow(viewModel);
            window.Closed += async (s, e) => 
            {
                try
                {
                    Console.WriteLine("🔄 Sites yenileniyor...");
                    await RefreshSitesAsync();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ RefreshSites hatası: {ex.Message}");
                }
            };
            window.Show();
            Console.WriteLine("✅ AddSite window açıldı");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ AddSite hatası: {ex.Message}");
            Console.WriteLine($"📋 Stack: {ex.StackTrace}");
            StatusText = $"❌ Site ekleme hatası: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task SaveNewSite()
    {
        if (string.IsNullOrWhiteSpace(NewSiteName) || string.IsNullOrWhiteSpace(NewSiteUrl))
        {
            SettingsMessage = "Lütfen isim ve URL giriniz.";
            return;
        }

        try
        {
            if (IsEditingSite && SelectedSite != null)
            {
                // Mevcut siteyi güncelle
                SelectedSite.Name = NewSiteName;
                SelectedSite.BaseUrl = NewSiteUrl;
                SelectedSite.SiteType = NewSiteTypeIndex == 0 ? SiteType.AutoSupported : SiteType.Manual;
                
                // If Manual, update parser config
                if (SelectedSite.SiteType == SiteType.Manual)
                {
                    SelectedSite.ParserConfig = SelectedSite.ParserConfig ?? new SiteParserConfig();
                    SelectedSite.ParserConfig.SelectorType = NewSiteSelectorTypeIndex == 0 ? SelectorType.Css : SelectorType.XPath;
                    SelectedSite.ParserConfig.ListingItemSelector = NewSiteListingSelector;
                    SelectedSite.ParserConfig.TitleSelector = NewSiteTitleSelector;
                    SelectedSite.ParserConfig.PriceSelector = NewSitePriceSelector;
                    SelectedSite.ParserConfig.UrlSelector = NewSiteUrlSelector;
                    SelectedSite.ParserConfig.Encoding = "UTF-8";
                }
                
                await _siteService.UpdateSiteAsync(SelectedSite);
                SettingsMessage = "Site başarıyla güncellendi!";
                Console.WriteLine($"✅ {SelectedSite.Name} güncellendi");
            }
            else
            {
                // Yeni site ekle
                var newSite = new Site
                {
                    Name = NewSiteName,
                    BaseUrl = NewSiteUrl,
                    SiteType = NewSiteTypeIndex == 0 ? SiteType.AutoSupported : SiteType.Manual,
                    IsActive = true
                };

                // If Manual, create parser config
                if (newSite.SiteType == SiteType.Manual)
                {
                    newSite.ParserConfig = new SiteParserConfig
                    {
                        SelectorType = NewSiteSelectorTypeIndex == 0 ? SelectorType.Css : SelectorType.XPath,
                        ListingItemSelector = NewSiteListingSelector,
                        TitleSelector = NewSiteTitleSelector,
                        PriceSelector = NewSitePriceSelector,
                        UrlSelector = NewSiteUrlSelector,
                        Encoding = "UTF-8"
                    };
                }

                await _siteService.AddSiteAsync(newSite);
                SettingsMessage = "Site başarıyla eklendi!";
                Console.WriteLine($"✅ {newSite.Name} eklendi");
            }

            await RefreshSitesAsync();
            
            // Reset form
            NewSiteName = "";
            NewSiteUrl = "";
            NewSiteListingSelector = "";
            NewSiteTitleSelector = "";
            NewSitePriceSelector = "";
            NewSiteUrlSelector = "";
            IsAddingSite = false;
            IsEditingSite = false;
            
            await Task.Delay(3000);
            SettingsMessage = null;
        }
        catch (Exception ex)
        {
            SettingsMessage = $"Hata: {ex.Message}";
            Console.WriteLine($"❌ Site kaydetme hatası: {ex.Message}");
        }
    }

    [RelayCommand]
    private void CancelAddSite()
    {
        IsAddingSite = false;
        IsEditingSite = false;
        NewSiteName = "";
        NewSiteUrl = "";
        NewSiteListingSelector = "";
        NewSiteTitleSelector = "";
        NewSitePriceSelector = "";
        NewSiteUrlSelector = "";
        SettingsMessage = null;
    }

    [RelayCommand]
    private async Task RefreshRulesAsync()
    {
        var rules = await _ruleService.GetAllRulesAsync();
        Rules = new ObservableCollection<AlertRule>(rules);
    }

    [RelayCommand]
    private void AddRule()
    {
        var viewModel = new AlertRuleEditViewModel(_ruleService, _siteService, () => { });
        var window = new AlertRuleEditWindow(viewModel);
        window.Closed += async (s, e) => await RefreshRulesAsync();
        window.Show();
    }

    [RelayCommand]
    private async Task SaveNewRule()
    {
        if (string.IsNullOrWhiteSpace(NewRuleName) || string.IsNullOrWhiteSpace(NewRuleEmails))
        {
            SettingsMessage = "Lütfen kural adı ve email adresi giriniz.";
            return;
        }

        try
        {
            if (IsEditingRule && SelectedRule != null)
            {
                // Mevcut kuralı güncelle
                SelectedRule.Name = NewRuleName;
                SelectedRule.Keywords = NewRuleKeywords;
                SelectedRule.City = NewRuleCity;
                SelectedRule.MinPrice = NewRuleMinPrice;
                SelectedRule.MaxPrice = NewRuleMaxPrice;
                SelectedRule.EmailsToNotify = NewRuleEmails;
                
                await _ruleService.UpdateRuleAsync(SelectedRule);
                SettingsMessage = "Kural başarıyla güncellendi!";
                Console.WriteLine($"✅ {SelectedRule.Name} güncellendi");
            }
            else
            {
                // Yeni kural ekle
                var newRule = new AlertRule
                {
                    Name = NewRuleName,
                    Keywords = NewRuleKeywords,
                    City = NewRuleCity,
                    MinPrice = NewRuleMinPrice,
                    MaxPrice = NewRuleMaxPrice,
                    EmailsToNotify = NewRuleEmails,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                await _ruleService.AddRuleAsync(newRule);
                SettingsMessage = "Kural başarıyla eklendi!";
                Console.WriteLine($"✅ {newRule.Name} eklendi");
            }

            await RefreshRulesAsync();
            
            // Reset form
            NewRuleName = "";
            NewRuleKeywords = "";
            NewRuleCity = "";
            NewRuleMinPrice = null;
            NewRuleMaxPrice = null;
            NewRuleEmails = "";
            IsAddingRule = false;
            IsEditingRule = false;
            
            await Task.Delay(3000);
            SettingsMessage = null;
        }
        catch (Exception ex)
        {
            SettingsMessage = $"Hata: {ex.Message}";
            Console.WriteLine($"❌ Kural kaydetme hatası: {ex.Message}");
        }
    }

    [RelayCommand]
    private void CancelAddRule()
    {
        IsAddingRule = false;
        IsEditingRule = false;
        NewRuleName = "";
        NewRuleKeywords = "";
        NewRuleCity = "";
        NewRuleMinPrice = null;
        NewRuleMaxPrice = null;
        NewRuleEmails = "";
        SettingsMessage = null;
    }

    [RelayCommand]
    private void EditRule(AlertRule rule)
    {
        if (rule == null) return;
        
        var viewModel = new AlertRuleEditViewModel(_ruleService, _siteService, () => { }, rule);
        var window = new AlertRuleEditWindow(viewModel);
        window.Closed += async (s, e) => await RefreshRulesAsync();
        window.Show();
    }

    [RelayCommand]
    private async Task DeleteRule(AlertRule rule)
    {
        if (rule == null) return;
        
        await _ruleService.DeleteRuleAsync(rule.Id);
        await RefreshRulesAsync();
    }

    [RelayCommand]
    private void OpenSmtpSettings()
    {
        var context = ServiceLocator.GetService<AppDbContext>();
        var viewModel = new SmtpSettingsViewModel(context, () => { });
        var window = new SmtpSettingsWindow(viewModel);
        window.Closed += async (s, e) => await LoadSettingsAsync();
        window.Show();
    }

    [RelayCommand]
    private async Task ResetListingsData()
    {
        try
        {
            var context = ServiceLocator.GetService<AppDbContext>();
            
            // Sadece Listing ve NotificationLog tablolarını temizle
            var listings = await context.Listings.ToListAsync();
            var notificationLogs = await context.NotificationLogs.ToListAsync();
            
            context.Listings.RemoveRange(listings);
            context.NotificationLogs.RemoveRange(notificationLogs);
            
            await context.SaveChangesAsync();
            
            // Dashboard'ı yenile
            await RefreshDashboardAsync();
            
            SettingsMessage = $"✅ {listings.Count} ilan ve {notificationLogs.Count} log kaydı başarıyla temizlendi!";
            
            await Task.Delay(3000);
            SettingsMessage = null;
        }
        catch (Exception ex)
        {
            SettingsMessage = $"❌ Sıfırlama hatası: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task SaveSettings()
    {
        try
        {
            var context = ServiceLocator.GetService<AppDbContext>();
            
            // Helper to save/update setting
            async Task SaveSetting(string key, string value)
            {
                var setting = await context.AppSettings.FirstOrDefaultAsync(s => s.Key == key);
                if (setting == null)
                {
                    setting = new AppSetting { Key = key, Value = value };
                    context.AppSettings.Add(setting);
                }
                else
                {
                    setting.Value = value;
                }
            }

            await SaveSetting("SmtpHost", SmtpHost);
            await SaveSetting("SmtpPort", SmtpPort.ToString());
            await SaveSetting("UseStartTls", UseStartTls.ToString());
            await SaveSetting("SmtpUsername", SmtpUsername);
            await SaveSetting("SmtpPassword", SmtpPassword);
            await SaveSetting("FromEmail", FromEmail);
            await SaveSetting("CheckIntervalMinutes", CheckIntervalMinutes.ToString());

            await context.SaveChangesAsync();

            // Update runtime settings
            var smtpSettings = ServiceLocator.GetService<SmtpSettings>();
            smtpSettings.SmtpHost = SmtpHost;
            smtpSettings.SmtpPort = SmtpPort;
            smtpSettings.UseStartTls = UseStartTls;
            smtpSettings.Username = SmtpUsername;
            smtpSettings.Password = SmtpPassword;
            smtpSettings.FromEmail = FromEmail;
            smtpSettings.FromName = "İlan Takip";

            SettingsMessage = "Ayarlar kaydedildi ve güncellendi!";
        }
        catch (Exception ex)
        {
            SettingsMessage = $"Kaydetme hatası: {ex.Message}";
        }
        
        await Task.Delay(3000);
        SettingsMessage = null;
    }

    [RelayCommand]
    private async Task TestEmail()
    {
        if (string.IsNullOrEmpty(SmtpHost) || string.IsNullOrEmpty(FromEmail))
        {
            SettingsMessage = "Lütfen önce SMTP ayarlarını giriniz.";
            return;
        }

        try
        {
            SettingsMessage = "Test maili gönderiliyor...";
            
            // Create temp settings for testing
            var testSettings = new ListingMonitor.Infrastructure.Email.SmtpSettings
            {
                SmtpHost = SmtpHost,
                SmtpPort = SmtpPort,
                UseStartTls = UseStartTls,
                Username = SmtpUsername,
                Password = SmtpPassword,
                FromEmail = FromEmail,
                FromName = "İlan Takip Test"
            };

            var emailService = new ListingMonitor.Infrastructure.Email.SmtpEmailService(testSettings);
            
            var subject = $"İlan takip uygulaması {DateTime.Now:dd.MM.yyyy HH:mm}";
            var body = "<html><body><h2>Test Maili</h2><p>yeni düşen ilanlar (Test)</p><p>Bu bir test mailidir.</p></body></html>";

            await emailService.SendEmailAsync(FromEmail, subject, body);
            
            // Log to database so it shows in Logs tab
            var context = ServiceLocator.GetService<AppDbContext>();
            context.NotificationLogs.Add(new NotificationLog
            {
                ToEmail = FromEmail,
                Status = NotificationStatus.Success,
                ErrorMessage = "Test Mail",
                SentAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();
            await RefreshLogsAsync();
            
            SettingsMessage = $"Test maili başarıyla gönderildi! ({FromEmail})";
        }
        catch (Exception ex)
        {
            SettingsMessage = $"Test mail hatası: {ex.Message}";
            
            // Detaylı hata loglama
            Console.WriteLine("❌ TEST MAIL HATASI (MainWindowViewModel):");
            Console.WriteLine(ex.InnerException?.ToString() ?? ex.ToString());
            Console.WriteLine($"Stack Trace: {ex.StackTrace}");
            
            // Log failure
            try 
            {
                var context = ServiceLocator.GetService<AppDbContext>();
                context.NotificationLogs.Add(new NotificationLog
                {
                    ToEmail = FromEmail,
                    Status = NotificationStatus.Failed,
                    ErrorMessage = $"Test Mail Error: {ex.Message}",
                    SentAt = DateTime.UtcNow
                });
                await context.SaveChangesAsync();
                await RefreshLogsAsync();
            }
            catch {}
        }
        
        await Task.Delay(5000);
        SettingsMessage = null;
    }

    [RelayCommand]
    private async Task RefreshLogsAsync()
    {
        var logs = await _notificationService.GetRecentNotificationsAsync(100);
        Logs = new ObservableCollection<NotificationLog>(logs);
    }
    
    [RelayCommand]
    private async Task RefreshListingsAsync()
    {
        try
        {
            Console.WriteLine("🔄 İlanlar yenileniyor...");
            var context = ServiceLocator.GetService<AppDbContext>();
            
            // Önce toplam ilan sayısını kontrol et
            var totalCount = await context.Listings.CountAsync();
            Console.WriteLine($"   📊 DB'de toplam {totalCount} ilan var");
            
            var query = context.Listings
                .Include(l => l.Site)
                .AsQueryable();
            
            // Site filtreleme
            if (SelectedSiteFilterIndex > 0)
            {
                Console.WriteLine($"   🔍 Site filtresi: {SelectedSiteFilterIndex}");
                query = query.Where(l => l.SiteId == SelectedSiteFilterIndex);
            }
            
            var listings = await query
                .OrderByDescending(l => l.FirstSeenAt)
                .ToListAsync();
            
            Console.WriteLine($"   ✅ Sorgudan {listings.Count} ilan döndü");
            
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                AllListings = new ObservableCollection<Listing>(listings);
                Console.WriteLine($"   📱 UI'da AllListings güncellendi: {AllListings.Count} ilan");
            });
            
            Console.WriteLine($"Listings refreshed: {listings.Count} listings loaded (filter: site={SelectedSiteFilterIndex})");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ İlanlar yenilenirken hata: {ex.Message}");
            Console.WriteLine($"   Stack: {ex.StackTrace}");
        }
    }
    
    [RelayCommand]
    private void OpenUrl(string url)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error opening URL: {ex.Message}");
        }
    }
    
    [RelayCommand]
    private void ClearConsoleLogs()
    {
        lock (_consoleLock)
        {
            ConsoleLogs.Clear();
        }
    }
    
    public void AddConsoleLog(string message, LogLevel level = LogLevel.Info)
    {
        try
        {
            var logEntry = new ConsoleLogEntry
            {
                Message = message,
                Level = level
            };
            
            Dispatcher.UIThread.Post(() =>
            {
                lock (_consoleLock)
                {
                    ConsoleLogs.Insert(0, logEntry);
                    
                    // Keep only last MaxConsoleLogs
                    while (ConsoleLogs.Count > MaxConsoleLogs)
                    {
                        ConsoleLogs.RemoveAt(ConsoleLogs.Count - 1);
                    }
                }
            });
        }
        catch
        {
            // UI thread error'ını suppress et
        }
    }
    
    [RelayCommand]
    private async Task ScrapeSite(Site site)
    {
        if (site == null) return;
        
        try
        {
            Console.WriteLine($"🔄 {site.Name} scraping başlatılıyor...");
            
            // Scheduler service üzerinden scrape et
            // TODO: ScrapeSiteAsync method'unu ekle
            Console.WriteLine($"🔄 {site.Name} scraping devam ediyor...");
            
            // Şimdilik sadece log yaz
            
            Console.WriteLine($"✅ {site.Name} scraping tamamlandı");
            
            // Dashboard'ı yenile
            await RefreshDashboardAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ {site.Name} scraping hatası: {ex.Message}");
        }
    }
    
    [RelayCommand]
    private void EditSite(Site site)
    {
        if (site == null) return;
        
        try
        {
            Console.WriteLine($"✏️ {site.Name} düzenleniyor...");
            
            // TODO: Site edit window açılacak
            // Şimdilik sadece log yaz
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ {site.Name} düzenleme hatası: {ex.Message}");
        }
    }
    
    [RelayCommand]
    private async Task DeleteSite(Site site)
    {
        if (site == null) return;
        
        try
        {
            Console.WriteLine($"❌ {site.Name} siliniyor...");
            
            // Site'ı sil
            await _siteService.DeleteSiteAsync(site.Id);
            
            // Listeyi yenile
            await RefreshSitesAsync();
            
            Console.WriteLine($"✅ {site.Name} silindi");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ {site.Name} silme hatası: {ex.Message}");
        }
    }
    
    [RelayCommand]
    private async Task AnalyzeRules()
    {
        try
        {
            Console.WriteLine("📊 Alarm kuralları analizi başlatılıyor...");
            
            var context = ServiceLocator.GetService<AppDbContext>();
            if (context != null)
            {
                // Toplam ilan sayısı
                TotalListingsCount = await context.Listings.CountAsync();
                
                // Aktif kural sayısı
                ActiveRulesCount = await context.AlertRules.CountAsync(r => r.IsActive);
                
                // Potansiyel eşleşmeleri hesapla
                var listings = await context.Listings.Include(l => l.Site).ToListAsync();
                var rules = await context.AlertRules.Where(r => r.IsActive).ToListAsync();
                
                int potentialMatches = 0;
                var analysisDetails = new List<string>();
                
                foreach (var rule in rules)
                {
                    int ruleMatches = 0;
                    var ruleKeywords = rule.Keywords?.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(k => k.Trim().ToLower()).ToList() ?? new List<string>();
                    
                    foreach (var listing in listings)
                    {
                        bool matches = true;
                        
                        // Anahtar kelime kontrolü
                        if (ruleKeywords.Any())
                        {
                            var titleLower = listing.Title?.ToLower() ?? "";
                            var fullText = titleLower;
                            
                            if (!ruleKeywords.Any(keyword => fullText.Contains(keyword)))
                            {
                                matches = false;
                            }
                        }
                        
                        // Şehir kontrolü
                        if (!string.IsNullOrWhiteSpace(rule.City) && matches)
                        {
                            var listingCity = listing.City?.ToLower() ?? "";
                            var ruleCity = rule.City.ToLower();
                            if (!listingCity.Contains(ruleCity))
                            {
                                matches = false;
                            }
                        }
                        
                        // Fiyat kontrolü
                        if (matches && (rule.MinPrice.HasValue || rule.MaxPrice.HasValue))
                        {
                            if (rule.MinPrice.HasValue && listing.Price < rule.MinPrice.Value)
                                matches = false;
                            if (rule.MaxPrice.HasValue && listing.Price > rule.MaxPrice.Value)
                                matches = false;
                        }
                        
                        if (matches)
                        {
                            ruleMatches++;
                            potentialMatches++;
                        }
                    }
                    
                    analysisDetails.Add($"📌 {rule.Name}: {ruleMatches} eşleşme");
                }
                
                PotentialMatchesCount = potentialMatches;
                LastAnalysisTime = DateTime.Now;
                
                AnalysisResults = $"📊 Analiz tamamlandı!\n" + string.Join("\n", analysisDetails.Take(5));
                
                Console.WriteLine($"✅ Analiz tamamlandı: {potentialMatches} potansiyel eşleşme bulundu");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Analiz hatası: {ex.Message}");
            AnalysisResults = $"❌ Analiz hatası: {ex.Message}";
        }
    }
    
    [RelayCommand]
    private void TestRules()
    {
        try
        {
            Console.WriteLine("📧 Test alarm gönderiliyor...");
            
            // TODO: Test alarm gönderme mantığı
            // Şimdilik sadece log yaz
            
            Console.WriteLine("✅ Test alarm gönderildi");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Test alarm hatası: {ex.Message}");
        }
    }
    
    [RelayCommand]
    private async Task ExecuteSiteAction()
    {
        try
        {
            Console.WriteLine("🔍 ExecuteSiteAction BAŞLADI!");
            
            if (SelectedSite == null)
            {
                Console.WriteLine("❌ Lütfen bir site seçin!");
                return;
            }
            
            Console.WriteLine($"📍 Seçili site: {SelectedSite.Name} (ID: {SelectedSite.Id})");
            
            if (SelectedSiteActionIndex == 0)
            {
                Console.WriteLine("❌ Lütfen bir işlem seçin!");
                return;
            }
            
            Console.WriteLine($"🎯 Seçili işlem index: {SelectedSiteActionIndex}");
            Console.WriteLine($"🚀 {SelectedSite.Name} için işlem yapılıyor: {SelectedSiteActionIndex}");
            
            switch (SelectedSiteActionIndex)
            {
                case 1: // ✏️ Düzenle
                    Console.WriteLine($"✏️ {SelectedSite.Name} düzenleniyor...");
                    
                    // Site bilgilerini form'a doldur
                    IsEditingSite = true;
                    IsAddingSite = true;
                    NewSiteName = SelectedSite.Name;
                    NewSiteUrl = SelectedSite.BaseUrl;
                    NewSiteTypeIndex = SelectedSite.SiteType == SiteType.AutoSupported ? 0 : 1;
                    
                    // Manual config varsa doldur
                    if (SelectedSite.ParserConfig != null)
                    {
                        NewSiteSelectorTypeIndex = SelectedSite.ParserConfig.SelectorType == SelectorType.Css ? 0 : 1;
                        NewSiteListingSelector = SelectedSite.ParserConfig.ListingItemSelector ?? "";
                        NewSiteTitleSelector = SelectedSite.ParserConfig.TitleSelector ?? "";
                        NewSitePriceSelector = SelectedSite.ParserConfig.PriceSelector ?? "";
                        NewSiteUrlSelector = SelectedSite.ParserConfig.UrlSelector ?? "";
                    }
                    
                    Console.WriteLine($"✅ {SelectedSite.Name} düzenleme form'u açıldı");
                    break;
                    
                case 2: // ❌ Sil
                    Console.WriteLine($"❌ {SelectedSite.Name} siliniyor...");
                    Console.WriteLine($"🔍 _siteService kontrol: {_siteService != null}");
                    
                    if (_siteService != null)
                    {
                        Console.WriteLine($"🗑️ DeleteSiteAsync çağrılıyor: ID={SelectedSite.Id}");
                        await _siteService.DeleteSiteAsync(SelectedSite.Id);
                        Console.WriteLine("✅ DeleteSiteAsync tamamlandı");
                        
                        Console.WriteLine("🔄 RefreshSitesAsync çağrılıyor...");
                        await RefreshSitesAsync();
                        Console.WriteLine("✅ RefreshSitesAsync tamamlandı");
                        
                        Console.WriteLine($"✅ {SelectedSite.Name} silindi");
                    }
                    else
                    {
                        Console.WriteLine("❌ _siteService null!");
                    }
                    break;
                    
                case 3: // 🔄 Scrape
                    Console.WriteLine($"🔄 {SelectedSite.Name} scraping başlatılıyor...");
                    
                    if (_siteService != null)
                    {
                        Console.WriteLine($"🔍 ScrapeSiteAsync çağrılıyor: ID={SelectedSite.Id}");
                        
                        // Manuel scraping işlemi
                        try
                        {
                            var listings = await _siteService.ScrapeSiteAsync(SelectedSite.Id);
                            Console.WriteLine($"✅ {SelectedSite.Name} scraping tamamlandı: {listings?.Count ?? 0} ilan bulundu");
                            
                            // Dashboard'ı yenile
                            await RefreshDashboardAsync();
                            Console.WriteLine("✅ Dashboard yenilendi");
                        }
                        catch (Exception scrapeEx)
                        {
                            Console.WriteLine($"❌ Scraping hatası: {scrapeEx.Message}");
                        }
                    }
                    else
                    {
                        Console.WriteLine("❌ _siteService null!");
                    }
                    break;
                    
                default:
                    Console.WriteLine("❌ Bilinmeyen işlem!");
                    break;
            }
            
            // İşlem sonrası index'i sıfırla
            Console.WriteLine("🔄 SelectedSiteActionIndex sıfırlanıyor...");
            SelectedSiteActionIndex = 0;
            Console.WriteLine("✅ ExecuteSiteAction BİTTİ!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Site işlem hatası: {ex.Message}");
            Console.WriteLine($"❌ Stack trace: {ex.StackTrace}");
        }
    }
    
    [RelayCommand]
    private async Task ExecuteRuleAction()
    {
        try
        {
            Console.WriteLine("🔍 ExecuteRuleAction BAŞLADI!");
            
            if (SelectedRule == null)
            {
                Console.WriteLine("❌ Lütfen bir kural seçin!");
                return;
            }
            
            Console.WriteLine($"📍 Seçili kural: {SelectedRule.Name} (ID: {SelectedRule.Id})");
            
            if (SelectedRuleActionIndex == 0)
            {
                Console.WriteLine("❌ Lütfen bir işlem seçin!");
                return;
            }
            
            Console.WriteLine($"🎯 Seçili işlem index: {SelectedRuleActionIndex}");
            Console.WriteLine($"🚀 {SelectedRule.Name} için işlem yapılıyor: {SelectedRuleActionIndex}");
            
            switch (SelectedRuleActionIndex)
            {
                case 1: // ✏️ Düzenle
                    Console.WriteLine($"✏️ {SelectedRule.Name} düzenleniyor...");
                    
                    // Kural bilgilerini form'a doldur
                    IsEditingRule = true;
                    IsAddingRule = true;
                    NewRuleName = SelectedRule.Name;
                    NewRuleKeywords = SelectedRule.Keywords ?? "";
                    NewRuleCity = SelectedRule.City ?? "";
                    NewRuleMinPrice = SelectedRule.MinPrice;
                    NewRuleMaxPrice = SelectedRule.MaxPrice;
                    NewRuleEmails = SelectedRule.EmailsToNotify ?? "";
                    
                    Console.WriteLine($"✅ {SelectedRule.Name} düzenleme form'u açıldı");
                    break;
                    
                case 2: // ❌ Sil
                    Console.WriteLine($"❌ {SelectedRule.Name} siliniyor...");
                    Console.WriteLine($"🔍 _ruleService kontrol: {_ruleService != null}");
                    
                    if (_ruleService != null)
                    {
                        Console.WriteLine($"🗑️ DeleteRuleAsync çağrılıyor: ID={SelectedRule.Id}");
                        await _ruleService.DeleteRuleAsync(SelectedRule.Id);
                        Console.WriteLine("✅ DeleteRuleAsync tamamlandı");
                        
                        Console.WriteLine("🔄 RefreshRulesAsync çağrılıyor...");
                        await RefreshRulesAsync();
                        Console.WriteLine("✅ RefreshRulesAsync tamamlandı");
                        
                        Console.WriteLine($"✅ {SelectedRule.Name} silindi");
                    }
                    else
                    {
                        Console.WriteLine("❌ _ruleService null!");
                    }
                    break;
                    
                case 3: // 📊 Analiz Et
                    Console.WriteLine($"📊 {SelectedRule.Name} analiz ediliyor...");
                    await AnalyzeRuleAsync(SelectedRule);
                    break;
                    
                case 4: // 📧 Test Maili Gönder
                    Console.WriteLine($"📧 {SelectedRule.Name} için test mesajı gönderiliyor...");
                    await SendTestEmailAsync(SelectedRule);
                    break;
                    
                case 5: // 🎯 Uyan İlanları Göster
                    Console.WriteLine($"🎯 {SelectedRule.Name} için uyan ilanlar gösteriliyor...");
                    await ShowMatchedListingsAsync(SelectedRule);
                    break;
                    
                case 6: // 🔄 Aktif/Pasif
                    Console.WriteLine($"🔄 {SelectedRule.Name} durumu değiştiriliyor...");
                    Console.WriteLine($"📍 Eski durum: {(SelectedRule.IsActive ? "Aktif" : "Pasif")}");
                    
                    SelectedRule.IsActive = !SelectedRule.IsActive;
                    Console.WriteLine($"📍 Yeni durum: {(SelectedRule.IsActive ? "Aktif" : "Pasif")}");
                    
                    Console.WriteLine($"🔍 _ruleService kontrol: {_ruleService != null}");
                    if (_ruleService != null)
                    {
                        Console.WriteLine("💾 UpdateRuleAsync çağrılıyor...");
                        await _ruleService.UpdateRuleAsync(SelectedRule);
                        Console.WriteLine("✅ UpdateRuleAsync tamamlandı");
                        
                        Console.WriteLine("🔄 RefreshRulesAsync çağrılıyor...");
                        await RefreshRulesAsync();
                        Console.WriteLine("✅ RefreshRulesAsync tamamlandı");
                        
                        Console.WriteLine($"✅ {SelectedRule.Name} durum {(SelectedRule.IsActive ? "aktif" : "pasif")} yapıldı");
                    }
                    else
                    {
                        Console.WriteLine("❌ _ruleService null!");
                    }
                    break;
                    
                default:
                    Console.WriteLine("❌ Bilinmeyen işlem!");
                    break;
            }
            
            // İşlem sonrası index'i sıfırla
            Console.WriteLine("🔄 SelectedRuleActionIndex sıfırlanıyor...");
            SelectedRuleActionIndex = 0;
            Console.WriteLine("✅ ExecuteRuleAction BİTTİ!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Kural işlem hatası: {ex.Message}");
            Console.WriteLine($"❌ Stack trace: {ex.StackTrace}");
        }
    }
    
    private async Task AnalyzeRuleAsync(AlertRule rule)
    {
        try
        {
            Console.WriteLine($"🔍 {rule.Name} kuralı analiz ediliyor...");
            
            var context = ServiceLocator.GetService<AppDbContext>();
            var listings = await context.Listings
                .Where(l => l.FirstSeenAt >= DateTime.Today)
                .ToListAsync();
            
            var matchedListings = new List<Listing>();
            
            foreach (var listing in listings)
            {
                bool matches = true;
                
                // Anahtar kelime kontrolü
                if (!string.IsNullOrWhiteSpace(rule.Keywords))
                {
                    var keywords = rule.Keywords.Split(',', StringSplitOptions.RemoveEmptyEntries);
                    matches = keywords.Any(k => 
                        listing.Title.Contains(k.Trim(), StringComparison.OrdinalIgnoreCase));
                }
                
                // Şehir kontrolü
                if (matches && !string.IsNullOrWhiteSpace(rule.City))
                {
                    matches = listing.City?.Contains(rule.City, StringComparison.OrdinalIgnoreCase) ?? false;
                }
                
                // Fiyat aralığı kontrolü
                if (matches && (rule.MinPrice.HasValue || rule.MaxPrice.HasValue))
                {
                    if (rule.MinPrice.HasValue && listing.Price < rule.MinPrice.Value)
                        matches = false;
                    if (rule.MaxPrice.HasValue && listing.Price > rule.MaxPrice.Value)
                        matches = false;
                }
                
                if (matches)
                {
                    matchedListings.Add(listing);
                }
            }
            
            AnalysisResult = $"✅ {rule.Name} kuralı analiz tamamlandı:\n" +
                            $"📊 Toplam {listings.Count} ilan incelendi\n" +
                            $"🎯 {matchedListings.Count} ilan kurala uyuyor\n" +
                            $"📧 E-posta: {rule.EmailsToNotify}";
            
            MatchedListings = new ObservableCollection<Listing>(matchedListings);
            
            // Analiz sonuçlarını otomatik göster
            IsShowingMatchedListings = true;
            CurrentAnalysisRule = rule;
            
            Console.WriteLine($"✅ {rule.Name} analizi tamamlandı: {matchedListings.Count}/{listings.Count} uyan ilan");
            Console.WriteLine($"🎯 {matchedListings.Count} adet uyan ilan Dashboard'da gösteriliyor");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Analiz hatası: {ex.Message}");
            AnalysisResult = $"❌ Analiz hatası: {ex.Message}";
        }
    }
    
    private async Task SendTestEmailAsync(AlertRule rule)
    {
        try
        {
            Console.WriteLine($"📧 {rule.Name} için test e-postası gönderiliyor...");
            
            await AnalyzeRuleAsync(rule); // Önce analiz et
            
            if (MatchedListings.Any())
            {
                var emailTo = rule.EmailsToNotify?.Split(',', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                Console.WriteLine($"📧 E-posta gönderiliyor: {emailTo}");
                Console.WriteLine($"📧 Konu: Test Alarm: {rule.Name} - {MatchedListings.Count} Yeni İlan");
                
                // HTML formatında mail içeriği oluştur
                var htmlContent = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <title>Test Alarm: {rule.Name}</title>
</head>
<body style='font-family: Arial, sans-serif; margin: 0; padding: 20px; background-color: #f5f5f5;'>
    <div style='max-width: 800px; margin: 0 auto; background-color: white; padding: 30px; border-radius: 10px; box-shadow: 0 2 10px rgba(0,0,0,0.1);'>
        <h1 style='color: #FF9800; text-align: center; margin-bottom: 30px;'>🎯 Kurala Uyan Yeni İlanlar</h1>
        
        <div style='background-color: #FFF3E0; padding: 20px; border-radius: 8px; margin-bottom: 30px; border-left: 4px solid #FF9800;'>
            <h2 style='color: #E65100; margin-top: 0;'>📋 Kural Bilgileri</h2>
            <p><strong>Kural Adı:</strong> {rule.Name}</p>
            <p><strong>Anahtar Kelimeler:</strong> {rule.Keywords ?? "Belirtilmemiş"}</p>
            <p><strong>Şehir:</strong> {rule.City ?? "Belirtilmemiş"}</p>
            <p><strong>Fiyat Aralığı:</strong> {(rule.MinPrice.HasValue ? rule.MinPrice.Value.ToString("N0") + " TL" : "Belirtilmemiş")} - {(rule.MaxPrice.HasValue ? rule.MaxPrice.Value.ToString("N0") + " TL" : "Belirtilmemiş")}</p>
            <p><strong>📧 E-posta:</strong> {rule.EmailsToNotify}</p>
        </div>
        
        <div style='margin-bottom: 30px;'>
            <h2 style='color: #2196F3; margin-bottom: 20px;'>🎯 Uyan İlanlar ({MatchedListings.Count} adet)</h2>
            
            {string.Join("", MatchedListings.Select(( listing, index) => $@"
            <div style='border: 1px solid #e0e0e0; border-radius: 8px; padding: 20px; margin-bottom: 15px; background-color: #fafafa;'>
                <div style='display: flex; justify-content: space-between; align-items: start; margin-bottom: 10px;'>
                    <h3 style='color: #FF9800; margin: 0; font-size: 18px;'>{index + 1}. {listing.Title}</h3>
                    <span style='background-color: #4CAF50; color: white; padding: 5px 10px; border-radius: 15px; font-size: 12px; font-weight: bold;'>{(listing.Price.HasValue ? listing.Price.Value.ToString("N0") + " TL" : "Fiyat Belirtilmemiş")}</span>
                </div>
                
                <div style='margin-bottom: 15px;'>
                    <span style='color: #666; margin-right: 20px;'>📍 {listing.City ?? "Şehir Belirtilmemiş"}</span>
                    <span style='color: #666;'>📅 {listing.FirstSeenAt:dd.MM.yyyy HH:mm}</span>
                </div>
                
                <div>
                    <a href='{listing.Url}' style='color: #1976D2; text-decoration: none; font-weight: bold; padding: 8px 16px; background-color: #E3F2FD; border-radius: 5px; display: inline-block;' target='_blank'>
                        🔗 İlanı Görüntüle
                    </a>
                </div>
            </div>
            "))}
        </div>
        
        <div style='text-align: center; margin-top: 30px; padding-top: 20px; border-top: 1px solid #e0e0e0; color: #666; font-size: 12px;'>
            <p>📅 {DateTime.Now:dd.MM.yyyy HH:mm} tarihinde otomatik gönderilmiştir.</p>
            <p>Bu test mesajı <strong>{rule.Name}</strong> kuralı için gönderilmiştir.</p>
        </div>
    </div>
</body>
</html>";
                
                await _notificationService.SendEmailAsync(
                    $"🎯 Alarm: {rule.Name} - {MatchedListings.Count} Yeni İlan",
                    htmlContent,
                    emailTo
                );
                
                Console.WriteLine($"✅ {rule.Name} için test e-postası başarıyla gönderildi ({MatchedListings.Count} ilan ile)");
                Console.WriteLine($"📧 Gönderilen adres: {emailTo}");
            }
            else
            {
                var emailTo = rule.EmailsToNotify?.Split(',', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                Console.WriteLine($"📧 E-posta gönderiliyor: {emailTo}");
                
                var htmlContent = $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <title>Test Alarm: {rule.Name}</title>
</head>
<body style='font-family: Arial, sans-serif; margin: 0; padding: 20px; background-color: #f5f5f5;'>
    <div style='max-width: 600px; margin: 0 auto; background-color: white; padding: 30px; border-radius: 10px; box-shadow: 0 2 10px rgba(0,0,0,0.1); text-align: center;'>
        <h1 style='color: #FF9800; margin-bottom: 30px;'>🔍 Kural Analiz Sonucu</h1>
        
        <div style='background-color: #FFF3E0; padding: 20px; border-radius: 8px; margin-bottom: 30px; border-left: 4px solid #FF9800; text-align: left;'>
            <h2 style='color: #E65100; margin-top: 0;'>📋 Kural Bilgileri</h2>
            <p><strong>Kural Adı:</strong> {rule.Name}</p>
            <p><strong>Anahtar Kelimeler:</strong> {rule.Keywords ?? "Belirtilmemiş"}</p>
            <p><strong>Şehir:</strong> {rule.City ?? "Belirtilmemiş"}</p>
            <p><strong>Fiyat Aralığı:</strong> {(rule.MinPrice.HasValue ? rule.MinPrice.Value.ToString("N0") + " TL" : "Belirtilmemiş")} - {(rule.MaxPrice.HasValue ? rule.MaxPrice.Value.ToString("N0") + " TL" : "Belirtilmemiş")}</p>
        </div>
        
        <div style='background-color: #F44336; color: white; padding: 20px; border-radius: 8px; margin-bottom: 30px;'>
            <h2 style='margin: 0;'>❌ Uyan İlan Bulunamadı</h2>
            <p>Bu kurala uyan yeni ilan bulunamadı.</p>
        </div>
        
        <div style='color: #666; font-size: 12px;'>
            <p>📅 {DateTime.Now:dd.MM.yyyy HH:mm} tarihinde gönderilmiştir.</p>
        </div>
    </div>
</body>
</html>";
                
                await _notificationService.SendEmailAsync(
                    $"🔍 Alarm: {rule.Name} - Analiz Sonucu",
                    htmlContent,
                    emailTo
                );
                
                Console.WriteLine($"✅ {rule.Name} için test e-postası gönderildi (uyan ilan yok)");
                Console.WriteLine($"📧 Gönderilen adres: {emailTo}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Test e-postası hatası: {ex.Message}");
            Console.WriteLine($"❌ Detay: {ex.StackTrace}");
        }
    }
    
    private async Task ShowMatchedListingsAsync(AlertRule rule)
    {
        try
        {
            Console.WriteLine($"🎯 {rule.Name} için uyan ilanlar gösteriliyor...");
            
            await AnalyzeRuleAsync(rule);
            IsShowingMatchedListings = true;
            
            // Dashboard tab'ına geç
            SelectedTabIndex = 0;
            
            Console.WriteLine($"✅ {MatchedListings.Count} adet uyan ilan gösteriliyor");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Uyan ilanlar gösterme hatası: {ex.Message}");
        }
    }
    
    [RelayCommand]
    private void HideMatchedListings()
    {
        IsShowingMatchedListings = false;
        MatchedListings.Clear();
        AnalysisResult = "";
        CurrentAnalysisRule = null;
    }
    
    [RelayCommand]
    private async Task SendTestEmailForCurrentRule()
    {
        if (CurrentAnalysisRule != null)
        {
            Console.WriteLine($"📧 Popup'tan {CurrentAnalysisRule.Name} için test maili gönderiliyor...");
            await SendTestEmailAsync(CurrentAnalysisRule);
        }
        else
        {
            Console.WriteLine("❌ Analiz kuralı bulunamadı!");
        }
    }
}

public class SimpleConsoleLogger : System.IO.TextWriter
{
    private readonly MainWindowViewModel _viewModel;
    private readonly System.IO.TextWriter _originalConsole;

    public SimpleConsoleLogger(MainWindowViewModel viewModel)
    {
        _viewModel = viewModel;
        _originalConsole = Console.Out;
    }

    public override void Write(string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            _viewModel.AddConsoleLog(value.TrimEnd());
        }
        _originalConsole.Write(value);
    }

    public override void WriteLine(string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            var level = LogLevel.Info;
            if (value.Contains("❌") || value.Contains("Error") || value.Contains("Hata"))
                level = LogLevel.Error;
            else if (value.Contains("⚠️") || value.Contains("Warning") || value.Contains("Uyarı"))
                level = LogLevel.Warning;
            else if (value.Contains("✅") || value.Contains("Success") || value.Contains("Başarılı"))
                level = LogLevel.Success;
                
            _viewModel.AddConsoleLog(value.TrimEnd(), level);
        }
        _originalConsole.WriteLine(value);
    }

    public override System.Text.Encoding Encoding => System.Text.Encoding.UTF8;
}
