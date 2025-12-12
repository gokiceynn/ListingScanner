using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ListingMonitor.Domain.Entities;
using ListingMonitor.Application.Services;
using ListingMonitor.Infrastructure.Data;
using ListingMonitor.Infrastructure.Email;
using Microsoft.EntityFrameworkCore;

namespace ListingMonitor.UI.ViewModels;

public partial class AlertRuleEditViewModel : ObservableObject
{
    private readonly AlertRuleService _ruleService;
    private readonly SiteService _siteService;
    private readonly Action _onClose;
    
    [ObservableProperty] private AlertRule? _rule;
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _keywords = "";
    [ObservableProperty] private decimal? _minPrice;
    [ObservableProperty] private decimal? _maxPrice;
    [ObservableProperty] private string _city = "";
    [ObservableProperty] private string _emailsToNotify = "";
    [ObservableProperty] private bool _isActive = true;
    [ObservableProperty] private bool _onlyNewListings = true;
    [ObservableProperty] private int? _siteId = null; // null = tüm siteler
    
    // Mail zamanlaması
    [ObservableProperty] private bool _enableScheduledEmail = false;
    [ObservableProperty] private int _emailIntervalHours = 6; // default 6 saat
    
    public int EmailIntervalHoursIndex
    {
        get => EmailIntervalHours switch
        {
            1 => 0,
            6 => 1,
            12 => 2,
            24 => 3,
            _ => 1
        };
        set => EmailIntervalHours = value switch
        {
            0 => 1,
            1 => 6,
            2 => 12,
            3 => 24,
            _ => 6
        };
    }
    
    [ObservableProperty] private string _message = "";
    [ObservableProperty] private bool _isEditing;
    [ObservableProperty] private List<Site> _availableSites = new();
    [ObservableProperty] private int _selectedSiteIndex = 0; // 0 = Tüm Siteler

    public AlertRuleEditViewModel(AlertRuleService ruleService, SiteService siteService, Action onClose, AlertRule? rule = null)
    {
        _ruleService = ruleService;
        _siteService = siteService;
        _onClose = onClose;
        _rule = rule;
        _isEditing = rule != null;
        
        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        try
        {
            // Load available sites
            var sites = await _siteService.GetAllSitesAsync();
            AvailableSites = sites.ToList();
            IsEditing = Rule != null;
        
            if (IsEditing)
            {
                LoadRuleData();
            }
        }
        catch (Exception ex)
        {
            Message = $"Veri yükleme hatası: {ex.Message}";
        }
    }

    private void LoadRuleData()
    {
        if (Rule == null) return;
        
        Name = Rule.Name;
        Keywords = Rule.Keywords ?? "";
        MinPrice = Rule.MinPrice;
        MaxPrice = Rule.MaxPrice;
        City = Rule.City ?? "";
        EmailsToNotify = Rule.EmailsToNotify;
        IsActive = Rule.IsActive;
        OnlyNewListings = Rule.OnlyNewListings;
        SiteId = Rule.SiteId;
        
        // Mail zamanlaması ayarları
        EnableScheduledEmail = Rule.EnableScheduledEmail;
        EmailIntervalHours = Rule.EmailIntervalHours ?? 6;
        
        // Set selected site index
        if (SiteId.HasValue)
        {
            var siteIndex = AvailableSites.FindIndex(s => s.Id == SiteId.Value);
            SelectedSiteIndex = siteIndex >= 0 ? siteIndex + 1 : 0; // +1 because 0 is "Tüm Siteler"
        }
        else
        {
            SelectedSiteIndex = 0; // Tüm Siteler
        }
    }

    partial void OnSelectedSiteIndexChanged(int value)
    {
        if (value == 0)
        {
            SiteId = null; // Tüm Siteler
        }
        else if (value > 0 && value <= AvailableSites.Count)
        {
            SiteId = AvailableSites[value - 1].Id;
        }
    }

    [RelayCommand]
    private async Task Save()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(EmailsToNotify))
            {
                Message = "Lütfen kural adı ve bildirim email adresi giriniz.";
                return;
            }

            // Validate email format (basic check)
            var emails = EmailsToNotify.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(e => e.Trim())
                .Where(e => e.Contains('@'))
                .ToList();

            if (!emails.Any())
            {
                Message = "Lütfen geçerli email adresleri giriniz (virgülle ayırın).";
                return;
            }

            if (IsEditing && Rule != null)
            {
                // Update existing rule
                Rule.Name = Name;
                Rule.Keywords = string.IsNullOrWhiteSpace(Keywords) ? null : Keywords;
                Rule.MinPrice = MinPrice;
                Rule.MaxPrice = MaxPrice;
                Rule.City = string.IsNullOrWhiteSpace(City) ? null : City;
                Rule.EmailsToNotify = string.Join(", ", emails);
                Rule.IsActive = IsActive;
                Rule.OnlyNewListings = OnlyNewListings;
                Rule.SiteId = SiteId;
                
                // Mail zamanlaması ayarları
                Rule.EnableScheduledEmail = EnableScheduledEmail;
                Rule.EmailIntervalHours = EnableScheduledEmail ? EmailIntervalHours : null;
                Rule.NextEmailSendAt = EnableScheduledEmail ? DateTime.UtcNow.AddHours(EmailIntervalHours) : null;

                await _ruleService.UpdateRuleAsync(Rule);
                Message = "Kural başarıyla güncellendi!";
            }
            else
            {
                // Create new rule
                var newRule = new AlertRule
                {
                    Name = Name,
                    Keywords = string.IsNullOrWhiteSpace(Keywords) ? null : Keywords,
                    MinPrice = MinPrice,
                    MaxPrice = MaxPrice,
                    City = string.IsNullOrWhiteSpace(City) ? null : City,
                    EmailsToNotify = string.Join(", ", emails),
                    IsActive = IsActive,
                    OnlyNewListings = OnlyNewListings,
                    SiteId = SiteId,
                    CreatedAt = DateTime.UtcNow,
                    
                    // Mail zamanlaması ayarları
                    EnableScheduledEmail = EnableScheduledEmail,
                    EmailIntervalHours = EnableScheduledEmail ? EmailIntervalHours : null,
                    NextEmailSendAt = EnableScheduledEmail ? DateTime.UtcNow.AddHours(EmailIntervalHours) : null
                };

                await _ruleService.AddRuleAsync(newRule);
                Message = "Kural başarıyla eklendi!";
            }

            await Task.Delay(2000);
            _onClose?.Invoke();
        }
        catch (Exception ex)
        {
            Message = $"Hata: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        _onClose?.Invoke();
    }

    [RelayCommand]
    private void TestRule()
    {
        Message = "Kural testi henüz implement edilmedi.";
    }
}
