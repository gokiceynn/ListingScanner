using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ListingMonitor.Domain.Entities;
using ListingMonitor.Domain.Enums;
using ListingMonitor.Application.Services;

namespace ListingMonitor.UI.ViewModels;

public partial class SiteEditViewModel : ObservableObject
{
    private readonly SiteService _siteService;
    private readonly Action _onClose;
    
    [ObservableProperty] private Site? _site;
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _baseUrl = "";
    [ObservableProperty] private SiteType _siteType = SiteType.Manual;
    [ObservableProperty] private bool _isActive = true;
    [ObservableProperty] private int? _checkIntervalMinutes;
    
    // Parser Config Properties
    [ObservableProperty] private SelectorType _selectorType = SelectorType.XPath;
    [ObservableProperty] private string _listingItemSelector = "";
    [ObservableProperty] private string _titleSelector = "";
    [ObservableProperty] private string _priceSelector = "";
    [ObservableProperty] private string _urlSelector = "";
    [ObservableProperty] private string _dateSelector = "";
    [ObservableProperty] private string _listingIdSelector = "";
    [ObservableProperty] private string _encoding = "UTF-8";
    
    [ObservableProperty] private string _message = "";
    [ObservableProperty] private bool _isEditing;

    public SiteEditViewModel(SiteService siteService, Action onClose, Site? site = null)
    {
        _siteService = siteService;
        _onClose = onClose;
        _site = site;
        _isEditing = site != null;
        
        if (IsEditing)
        {
            LoadSiteData();
        }
    }

    private void LoadSiteData()
    {
        if (Site == null) return;
        
        Name = Site.Name;
        BaseUrl = Site.BaseUrl;
        SiteType = Site.SiteType;
        IsActive = Site.IsActive;
        CheckIntervalMinutes = Site.CheckIntervalMinutes;
        
        if (Site.ParserConfig != null)
        {
            SelectorType = Site.ParserConfig.SelectorType;
            ListingItemSelector = Site.ParserConfig.ListingItemSelector;
            TitleSelector = Site.ParserConfig.TitleSelector;
            PriceSelector = Site.ParserConfig.PriceSelector;
            UrlSelector = Site.ParserConfig.UrlSelector;
            DateSelector = Site.ParserConfig.DateSelector ?? "";
            ListingIdSelector = Site.ParserConfig.ListingIdSelector ?? "";
            Encoding = Site.ParserConfig.Encoding ?? "UTF-8";
        }
    }

    [RelayCommand]
    private async Task Save()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(BaseUrl))
            {
                Message = "Lütfen site adı ve URL giriniz.";
                return;
            }

            if (SiteType == SiteType.Manual)
            {
                if (string.IsNullOrWhiteSpace(ListingItemSelector) || 
                    string.IsNullOrWhiteSpace(TitleSelector) || 
                    string.IsNullOrWhiteSpace(UrlSelector))
                {
                    Message = "Manuel site için zorunlu seçicileri giriniz (İlan Kartı, Başlık, URL).";
                    return;
                }
            }

            if (IsEditing && Site != null)
            {
                // Update existing site
                Site.Name = Name;
                Site.BaseUrl = BaseUrl;
                Site.SiteType = SiteType;
                Site.IsActive = IsActive;
                Site.CheckIntervalMinutes = CheckIntervalMinutes;
                Site.UpdatedAt = DateTime.UtcNow;

                if (SiteType == SiteType.Manual)
                {
                    if (Site.ParserConfig == null)
                    {
                        Site.ParserConfig = new SiteParserConfig();
                    }
                    
                    Site.ParserConfig.SelectorType = SelectorType;
                    Site.ParserConfig.ListingItemSelector = ListingItemSelector;
                    Site.ParserConfig.TitleSelector = TitleSelector;
                    Site.ParserConfig.PriceSelector = PriceSelector;
                    Site.ParserConfig.UrlSelector = UrlSelector;
                    Site.ParserConfig.DateSelector = string.IsNullOrWhiteSpace(DateSelector) ? null : DateSelector;
                    Site.ParserConfig.ListingIdSelector = string.IsNullOrWhiteSpace(ListingIdSelector) ? null : ListingIdSelector;
                    Site.ParserConfig.Encoding = Encoding;
                }

                await _siteService.UpdateSiteAsync(Site);
                Message = "Site başarıyla güncellendi!";
            }
            else
            {
                // Create new site
                var newSite = new Site
                {
                    Name = Name,
                    BaseUrl = BaseUrl,
                    SiteType = SiteType,
                    IsActive = IsActive,
                    CheckIntervalMinutes = CheckIntervalMinutes,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                if (SiteType == SiteType.Manual)
                {
                    newSite.ParserConfig = new SiteParserConfig
                    {
                        SelectorType = SelectorType,
                        ListingItemSelector = ListingItemSelector,
                        TitleSelector = TitleSelector,
                        PriceSelector = PriceSelector,
                        UrlSelector = UrlSelector,
                        DateSelector = string.IsNullOrWhiteSpace(DateSelector) ? null : DateSelector,
                        ListingIdSelector = string.IsNullOrWhiteSpace(ListingIdSelector) ? null : ListingIdSelector,
                        Encoding = Encoding
                    };
                }

                await _siteService.AddSiteAsync(newSite);
                Message = "Site başarıyla eklendi!";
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
    private void TestSelectors()
    {
        Message = "Seçici testi henüz implement edilmedi.";
    }
}
