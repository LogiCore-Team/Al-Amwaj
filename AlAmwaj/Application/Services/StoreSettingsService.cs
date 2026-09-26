using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using AlAmwaj.Models;
using AlAmwaj.Services.Caching;
namespace AlAmwaj.Application.Services{
    public sealed record FooterSettings(
        string? WhatsAppNumber,
        string? InstagramLink,
        string? TwitterLink,
        string? TikTokLink);

    public sealed record PaymentMethodPresentation(
        string StoredType,
        string Name,
        string AccountHolderName,
        string AccountNumber,
        string? Instructions,
        bool IsConfigured)
    {
        public string Description => !string.IsNullOrWhiteSpace(Instructions)
            ? Instructions
            : !string.IsNullOrWhiteSpace(AccountHolderName) || !string.IsNullOrWhiteSpace(AccountNumber)
                ? "استخدم بيانات التحويل الموضحة مع الطلب."
                : IsConfigured
                    ? "طريقة الدفع المسجلة لهذا الطلب."
                    : "تفاصيل هذه الطريقة غير متاحة حالياً.";
    }

    public class StoreSettingsService
    {
        private readonly NeondbContext _context;
        private readonly ILogger<StoreSettingsService> _logger;
        private readonly IMemoryCache _cache;
        private readonly BackendCacheOptions _cacheOptions;
        private readonly ICacheInvalidationService _invalidationService;
        private static readonly SemaphoreSlim SettingsLock = new(1, 1);
        private const string SettingsCacheKey = StorefrontCacheKeys.StoreSettings;
        private const string FooterCacheKey = StorefrontCacheKeys.FooterSettings;
        private static long _cacheVersion;

        private static readonly PaymentMethodDefinition[] PaymentMethodDefinitions =
        [
            new("al-amqi", "العمقي", "ExchangeCompany"),
            new("bin-dawl", "بن دول", "Bank"),
            new("al-basiri", "البسيري", "ExchangeCompany"),
            new("other", "أخرى", "Other")
        ];

        public StoreSettingsService(
            NeondbContext context,
            ILogger<StoreSettingsService> logger,
            IMemoryCache cache,
            IOptions<BackendCacheOptions> cacheOptions,
            ICacheInvalidationService invalidationService)
        {
            _context = context;
            _logger = logger;
            _cache = cache;
            _cacheOptions = cacheOptions.Value;
            _invalidationService = invalidationService;
        }

        public async Task<FooterSettings> GetFooterSettingsAsync(bool bypassCache = false)
        {
            if (!bypassCache && _cache.TryGetValue(FooterCacheKey, out FooterSettings? cachedFooter) && cachedFooter != null)
                return cachedFooter;

            if (!bypassCache && _cache.TryGetValue(SettingsCacheKey, out StoreSettings? cachedSettings) && cachedSettings != null)
            {
                var footer = ToFooterSettings(cachedSettings);
                _cache.Set(FooterCacheKey, footer, _cacheOptions.SettingsDuration);
                return footer;
            }

            try
            {
                var loadVersion = Volatile.Read(ref _cacheVersion);
                var strategy = _context.Database.CreateExecutionStrategy();
                var footerData = await strategy.ExecuteAsync(async () =>
                    await _context.Storesettings
                        .AsNoTracking()
                        .OrderBy(s => s.Id)
                        .Select(s => new FooterSettings(
                            s.Whatsappnumber,
                            s.Instagramlink,
                            s.Twitterlink,
                            s.Tiktoklink))
                        .FirstOrDefaultAsync());

                var footer = footerData ?? new FooterSettings(string.Empty, string.Empty, string.Empty, string.Empty);
                if (loadVersion == Volatile.Read(ref _cacheVersion))
                    _cache.Set(FooterCacheKey, footer, _cacheOptions.SettingsDuration);
                return footer;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading footer settings from database.");
                return new FooterSettings(string.Empty, string.Empty, string.Empty, string.Empty);
            }
        }

        public async Task<StoreSettings> GetSettingsAsync(bool bypassCache = false)
        {
            if (!bypassCache && _cache.TryGetValue(SettingsCacheKey, out StoreSettings? cachedSettings) && cachedSettings != null)
            {
                CurrencyHelper.ActiveCurrencyCode = cachedSettings.CurrencyCode;
                return CloneSettings(cachedSettings);
            }

            await SettingsLock.WaitAsync();
            try
            {
                if (!bypassCache && _cache.TryGetValue(SettingsCacheKey, out cachedSettings) && cachedSettings != null)
                {
                    CurrencyHelper.ActiveCurrencyCode = cachedSettings.CurrencyCode;
                    return CloneSettings(cachedSettings);
                }

                var loadVersion = Volatile.Read(ref _cacheVersion);
                var settings = await GetExistingSettingsAsync();
                if (settings == null)
                {
                    settings = new StoreSettings();
                    NormalizeSettings(settings);
                    _context.Storesettings.Add(ToEntity(settings));
                    await _context.SaveChangesAsync();
                }

                var paymentMethods = await _context.Paymentmethods
                    .AsNoTracking()
                    .Where(method => method.Storesettingsid == settings.Id)
                    .OrderBy(method => method.Id)
                    .ToListAsync();
                ApplyPaymentMethods(settings, paymentMethods);

                CurrencyHelper.ActiveCurrencyCode = settings.CurrencyCode;

                var cachedCopy = CloneSettings(settings);
                if (loadVersion == Volatile.Read(ref _cacheVersion))
                {
                    _cache.Set(SettingsCacheKey, cachedCopy, _cacheOptions.SettingsDuration);
                    _cache.Set(FooterCacheKey, ToFooterSettings(cachedCopy), _cacheOptions.SettingsDuration);
                }
                return CloneSettings(cachedCopy);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading store settings from database.");
                return new StoreSettings();
            }
            finally
            {
                SettingsLock.Release();
            }
        }

        public StoreSettings GetSettings()
        {
            return GetSettingsAsync().GetAwaiter().GetResult();
        }

        public async Task SaveSettingsAsync(StoreSettings settings)
        {
            try
            {
                NormalizeSettings(settings);

                var settingsRows = await _context.Storesettings
                    .OrderBy(row => row.Id)
                    .ToListAsync();

                Storesetting officialSettings;
                if (settingsRows.Count == 0)
                {
                    officialSettings = ToEntity(settings);
                    _context.Storesettings.Add(officialSettings);
                    _logger.LogInformation("Creating the first store settings row.");
                    await _context.SaveChangesAsync();
                }
                else
                {
                    officialSettings = settingsRows.First();
                    ApplySettings(officialSettings, settings);
                    _logger.LogInformation("Updating store settings row {SettingsId} from posted row {PostedSettingsId}.", officialSettings.Id, settings.Id);

                    if (settingsRows.Count > 1)
                    {
                        _context.Storesettings.RemoveRange(settingsRows.Skip(1));
                        _logger.LogWarning("Removed {DuplicateCount} duplicate store settings rows.", settingsRows.Count - 1);
                    }
                }

                if (settings.AdditionalPaymentMethods.Count > 0 || !string.IsNullOrWhiteSpace(settings.OmqiAccountNumber))
                {
                    await UpsertPaymentMethodAsync(officialSettings.Id, "al-amqi", settings.OmqiPaymentName, "العمقي", settings.OmqiAccountName, settings.OmqiAccountNumber, null);
                    await UpsertPaymentMethodAsync(officialSettings.Id, "bin-dawl", settings.BinDowalPaymentName, "بن دول", settings.BinDowalAccountName, settings.BinDowalAccountNumber, null);
                    await UpsertPaymentMethodAsync(officialSettings.Id, "al-basiri", settings.BusairiPaymentName, "البسيري", settings.BusairiAccountName, settings.BusairiAccountNumber, null);
                    await UpsertPaymentMethodAsync(officialSettings.Id, "other", settings.OtherPaymentName, "أخرى", "طريقة دفع أخرى", string.Empty, settings.OtherPaymentInstructions);
                    await SyncAdditionalPaymentMethodsAsync(officialSettings.Id, settings.AdditionalPaymentMethods);
                }

                await _context.SaveChangesAsync();
                CurrencyHelper.ActiveCurrencyCode = settings.CurrencyCode;
                InvalidateCache();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving store settings to database.");
                throw;
            }
        }

        public void SaveSettings(StoreSettings settings)
        {
            SaveSettingsAsync(settings).GetAwaiter().GetResult();
        }

        private static void NormalizeSettings(StoreSettings settings)
        {
            settings.StoreName = string.IsNullOrWhiteSpace(settings.StoreName) ? "محلات الأمواج" : settings.StoreName.Trim();
            settings.StoreDescription = string.IsNullOrWhiteSpace(settings.StoreDescription) ? "محلات الأمواج لمعدات الاصطياد والرحلات البحرية بالجملة والتجزئة" : settings.StoreDescription.Trim();
            settings.StoreLogoUrl = string.IsNullOrWhiteSpace(settings.StoreLogoUrl) ? "/images/al-amwaj-logo.webp" : settings.StoreLogoUrl.Trim();
            settings.CurrencyCode = string.IsNullOrWhiteSpace(settings.CurrencyCode) ? "YER" : settings.CurrencyCode.Trim().ToUpperInvariant();
            settings.PriceDisplaySetting = string.IsNullOrWhiteSpace(settings.PriceDisplaySetting) ? "SymbolAfter" : settings.PriceDisplaySetting.Trim();
            settings.WhatsAppNumber = string.Concat((settings.WhatsAppNumber ?? "967777050905").Where(char.IsDigit));
            if (string.IsNullOrWhiteSpace(settings.WhatsAppNumber))
            {
                settings.WhatsAppNumber = "967777050905";
            }

            settings.ContactEmail = (settings.ContactEmail ?? string.Empty).Trim();
            settings.InstagramLink = (settings.InstagramLink ?? string.Empty).Trim();
            settings.TwitterLink = (settings.TwitterLink ?? string.Empty).Trim();
            settings.TikTokLink = (settings.TikTokLink ?? string.Empty).Trim();
            settings.BrandsMarquee = string.IsNullOrWhiteSpace(settings.BrandsMarquee)
                ? "Shimano, Daiwa, Penn, Rapala, Mustad, Garmin, Abu Garcia"
                : settings.BrandsMarquee.Trim();
            settings.HeroMarketingText = string.IsNullOrWhiteSpace(settings.HeroMarketingText)
                ? "متجر الأمواج الأول | تجهيز رحلات الصيد ومعدات المحترفين"
                : settings.HeroMarketingText.Trim();
            settings.HeroMarketingDesc = string.IsNullOrWhiteSpace(settings.HeroMarketingDesc)
                ? "وجهتكم المتكاملة لأجود قصبات وبكرات وخيوط الصيد الأصلية من أشهر الماركات العالمية، بأسعار منافسة للأفراد والمحلات بالجملة والتجزئة."
                : settings.HeroMarketingDesc.Trim();
            settings.OmqiPaymentName = NormalizePaymentName(settings.OmqiPaymentName, "العمقي");
            settings.OmqiAccountName = string.IsNullOrWhiteSpace(settings.OmqiAccountName) ? "محلات الأمواج لتجارة أدوات الصيد" : settings.OmqiAccountName.Trim();
            settings.OmqiAccountNumber = settings.OmqiAccountNumber ?? string.Empty;
            settings.BusairiPaymentName = NormalizePaymentName(settings.BusairiPaymentName, "البسيري");
            settings.BusairiAccountName = string.IsNullOrWhiteSpace(settings.BusairiAccountName) ? "محلات الأمواج لتجارة أدوات الصيد" : settings.BusairiAccountName.Trim();
            settings.BusairiAccountNumber = settings.BusairiAccountNumber ?? string.Empty;
            settings.BinDowalPaymentName = NormalizePaymentName(settings.BinDowalPaymentName, "بن دول");
            settings.BinDowalAccountName = string.IsNullOrWhiteSpace(settings.BinDowalAccountName) ? "محلات الأمواج لتجارة أدوات الصيد" : settings.BinDowalAccountName.Trim();
            settings.BinDowalAccountNumber = settings.BinDowalAccountNumber ?? string.Empty;
            settings.OtherPaymentName = NormalizePaymentName(settings.OtherPaymentName, "أخرى");
            settings.OtherPaymentInstructions = settings.OtherPaymentInstructions ?? string.Empty;
        }

        private static string NormalizePaymentName(string? name, string fallback)
        {
            var trimmedName = name?.Trim();
            return string.IsNullOrWhiteSpace(trimmedName) ? fallback : trimmedName;
        }

        private static void ApplySettings(Storesetting target, StoreSettings source)
        {
            target.Whatsappnumber = source.WhatsAppNumber;
            target.Currencycode = string.IsNullOrWhiteSpace(source.CurrencyCode) ? "YER" : source.CurrencyCode.Trim().ToUpperInvariant();
            target.Contactemail = source.ContactEmail;
            target.Instagramlink = source.InstagramLink;
            target.Twitterlink = source.TwitterLink;
            target.Tiktoklink = source.TikTokLink;
            target.Featuredcategoryid = source.FeaturedCategoryId;
            target.Heromarketingtext = string.IsNullOrWhiteSpace(source.HeroMarketingText)
                ? "متجر الأمواج الأول | تجهيز رحلات الصيد ومعدات المحترفين"
                : source.HeroMarketingText.Trim();

            var metadata = new StoreMetadataPayload
            {
                StoreName = source.StoreName,
                StoreDescription = source.StoreDescription,
                StoreLogoUrl = source.StoreLogoUrl,
                PriceDisplaySetting = source.PriceDisplaySetting,
                HeroMarketingText = target.Heromarketingtext,
                HeroMarketingDesc = string.IsNullOrWhiteSpace(source.HeroMarketingDesc)
                    ? "وجهتكم المتكاملة لأجود قصبات وبكرات وخيوط الصيد الأصلية من أشهر الماركات العالمية، بأسعار منافسة للأفراد والمحلات بالجملة والتجزئة."
                    : source.HeroMarketingDesc.Trim(),
                BrandsMarquee = string.IsNullOrWhiteSpace(source.BrandsMarquee)
                    ? "Shimano, Daiwa, Penn, Rapala, Mustad, Garmin, Abu Garcia"
                    : source.BrandsMarquee.Trim()
            };
            target.Heromarketingdesc = System.Text.Json.JsonSerializer.Serialize(metadata);
        }

        private static Storesetting ToEntity(StoreSettings settings)
        {
            var heroText = string.IsNullOrWhiteSpace(settings.HeroMarketingText)
                ? "متجر الأمواج الأول | تجهيز رحلات الصيد ومعدات المحترفين"
                : settings.HeroMarketingText.Trim();
            var heroDesc = string.IsNullOrWhiteSpace(settings.HeroMarketingDesc)
                ? "وجهتكم المتكاملة لأجود قصبات وبكرات وخيوط الصيد الأصلية من أشهر الماركات العالمية، بأسعار منافسة للأفراد والمحلات بالجملة والتجزئة."
                : settings.HeroMarketingDesc.Trim();
            var brandsMarquee = string.IsNullOrWhiteSpace(settings.BrandsMarquee)
                ? "Shimano, Daiwa, Penn, Rapala, Mustad, Garmin, Abu Garcia"
                : settings.BrandsMarquee.Trim();

            var metadata = new StoreMetadataPayload
            {
                StoreName = settings.StoreName,
                StoreDescription = settings.StoreDescription,
                StoreLogoUrl = settings.StoreLogoUrl,
                PriceDisplaySetting = settings.PriceDisplaySetting,
                HeroMarketingText = heroText,
                HeroMarketingDesc = heroDesc,
                BrandsMarquee = brandsMarquee
            };

            return new Storesetting
            {
                Whatsappnumber = settings.WhatsAppNumber,
                Currencycode = string.IsNullOrWhiteSpace(settings.CurrencyCode) ? "YER" : settings.CurrencyCode.Trim().ToUpperInvariant(),
                Contactemail = settings.ContactEmail,
                Instagramlink = settings.InstagramLink,
                Twitterlink = settings.TwitterLink,
                Tiktoklink = settings.TikTokLink,
                Featuredcategoryid = settings.FeaturedCategoryId,
                Heromarketingtext = heroText,
                Heromarketingdesc = System.Text.Json.JsonSerializer.Serialize(metadata)
            };
        }

        public async Task<IReadOnlyList<Paymentmethod>> GetCheckoutPaymentMethodsAsync()
        {
            var settings = await GetExistingSettingsAsync();
            var settingsId = settings?.Id ?? 1;
            var storedMethods = await _context.Paymentmethods
                .AsNoTracking()
                .Where(method => method.Storesettingsid == settingsId)
                .OrderBy(method => method.Id)
                .ToListAsync();

            var builtInMethods = PaymentMethodDefinitions
                .Select(definition =>
                {
                    var method = FindPaymentMethod(storedMethods, definition.Code, definition.Name, definition.LegacyType);
                    return new Paymentmethod
                    {
                        Type = definition.Code,
                        Name = method?.Name?.Trim() is { Length: > 0 } storedName ? storedName : definition.Name,
                        Accountholdername = method?.Accountholdername ?? string.Empty,
                        Accountnumber = method?.Accountnumber ?? string.Empty,
                        Instructions = method?.Instructions,
                        Isactive = method?.Isactive ?? true,
                        Storesettingsid = settingsId
                    };
                })
                .ToList();

            var additionalMethods = storedMethods
                .Where(method => method.Isactive && !IsBuiltInPaymentMethod(method))
                .ToList();

            var otherMethod = builtInMethods.FirstOrDefault(method =>
                string.Equals(method.Type, "other", StringComparison.OrdinalIgnoreCase));
            var orderedMethods = builtInMethods
                .Where(method => !string.Equals(method.Type, "other", StringComparison.OrdinalIgnoreCase))
                .Concat(additionalMethods)
                .ToList();

            if (otherMethod != null)
            {
                orderedMethods.Add(otherMethod);
            }

            return orderedMethods;
        }

        public async Task<IReadOnlyDictionary<string, PaymentMethodPresentation>> GetPaymentMethodPresentationsAsync(
            IEnumerable<string?> storedTypes,
            CancellationToken cancellationToken = default)
        {
            var types = storedTypes
                .Where(type => !string.IsNullOrWhiteSpace(type))
                .Select(type => type!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var result = new Dictionary<string, PaymentMethodPresentation>(StringComparer.OrdinalIgnoreCase);
            if (types.Length == 0)
                return result;

            var configuredMethods = await _context.Paymentmethods
                .AsNoTracking()
                .OrderBy(method => method.Storesettingsid)
                .ThenBy(method => method.Id)
                .ToListAsync(cancellationToken);

            foreach (var storedType in types)
            {
                var method = configuredMethods.FirstOrDefault(candidate =>
                    string.Equals(candidate.Type, storedType, StringComparison.OrdinalIgnoreCase));
                var definition = PaymentMethodDefinitions.FirstOrDefault(candidate =>
                    string.Equals(candidate.Code, storedType, StringComparison.OrdinalIgnoreCase));
                if (method == null && definition != null)
                {
                    method = FindPaymentMethod(
                        configuredMethods,
                        definition.Code,
                        definition.Name,
                        definition.LegacyType);
                }

                result[storedType] = method == null
                    ? new PaymentMethodPresentation(
                        storedType,
                        "طريقة دفع مسجلة سابقاً",
                        string.Empty,
                        string.Empty,
                        null,
                        false)
                    : new PaymentMethodPresentation(
                        storedType,
                        string.IsNullOrWhiteSpace(method.Name) ? "طريقة دفع مسجلة" : method.Name.Trim(),
                        method.Accountholdername?.Trim() ?? string.Empty,
                        method.Accountnumber?.Trim() ?? string.Empty,
                        string.IsNullOrWhiteSpace(method.Instructions) ? null : method.Instructions.Trim(),
                        true);
            }

            return result;
        }

        private static StoreSettings ToModel(Storesetting entity)
        {
            const string defaultHeroText = "متجر الأمواج الأول | تجهيز رحلات الصيد ومعدات المحترفين";
            const string defaultHeroDesc = "وجهتكم المتكاملة لأجود قصبات وبكرات وخيوط الصيد الأصلية من أشهر الماركات العالمية، بأسعار منافسة للأفراد والمحلات بالجملة والتجزئة.";
            const string defaultBrands = "Shimano, Daiwa, Penn, Rapala, Mustad, Garmin, Abu Garcia";

            var model = new StoreSettings
            {
                Id = entity.Id,
                WhatsAppNumber = entity.Whatsappnumber ?? "967777050905",
                CurrencyCode = string.IsNullOrWhiteSpace(entity.Currencycode) ? "YER" : entity.Currencycode.Trim().ToUpperInvariant(),
                ContactEmail = entity.Contactemail ?? string.Empty,
                InstagramLink = entity.Instagramlink ?? string.Empty,
                TwitterLink = entity.Twitterlink ?? string.Empty,
                TikTokLink = entity.Tiktoklink ?? string.Empty,
                FeaturedCategoryId = entity.Featuredcategoryid,
                HeroMarketingText = !string.IsNullOrWhiteSpace(entity.Heromarketingtext) && !entity.Heromarketingtext.Trim().StartsWith("{") ? entity.Heromarketingtext : defaultHeroText,
                HeroMarketingDesc = defaultHeroDesc,
                BrandsMarquee = defaultBrands
            };

            if (!string.IsNullOrWhiteSpace(entity.Heromarketingdesc) && entity.Heromarketingdesc.TrimStart().StartsWith("{"))
            {
                try
                {
                    var metadata = System.Text.Json.JsonSerializer.Deserialize<StoreMetadataPayload>(entity.Heromarketingdesc);
                    if (metadata != null)
                    {
                        model.StoreName = !string.IsNullOrWhiteSpace(metadata.StoreName) ? metadata.StoreName : (!string.IsNullOrWhiteSpace(entity.Heromarketingtext) ? entity.Heromarketingtext : "محلات الأمواج");
                        model.StoreDescription = !string.IsNullOrWhiteSpace(metadata.StoreDescription) ? metadata.StoreDescription : "محلات الأمواج لمعدات الاصطياد والرحلات البحرية بالجملة والتجزئة";
                        model.StoreLogoUrl = !string.IsNullOrWhiteSpace(metadata.StoreLogoUrl) ? metadata.StoreLogoUrl : "/images/al-amwaj-logo.webp";
                        model.PriceDisplaySetting = !string.IsNullOrWhiteSpace(metadata.PriceDisplaySetting) ? metadata.PriceDisplaySetting : "SymbolAfter";
                        model.HeroMarketingText = !string.IsNullOrWhiteSpace(metadata.HeroMarketingText)
                            ? metadata.HeroMarketingText
                            : model.HeroMarketingText;
                        model.HeroMarketingDesc = !string.IsNullOrWhiteSpace(metadata.HeroMarketingDesc)
                            ? metadata.HeroMarketingDesc
                            : defaultHeroDesc;
                        model.BrandsMarquee = !string.IsNullOrWhiteSpace(metadata.BrandsMarquee)
                            ? metadata.BrandsMarquee
                            : defaultBrands;
                    }
                }
                catch
                {
                    model.StoreName = !string.IsNullOrWhiteSpace(entity.Heromarketingtext) ? entity.Heromarketingtext : "محلات الأمواج";
                    model.StoreDescription = !string.IsNullOrWhiteSpace(entity.Heromarketingdesc) ? entity.Heromarketingdesc : "محلات الأمواج لمعدات الاصطياد والرحلات البحرية بالجملة والتجزئة";
                    model.StoreLogoUrl = "/images/al-amwaj-logo.webp";
                    model.PriceDisplaySetting = "SymbolAfter";
                    model.HeroMarketingText = defaultHeroText;
                    model.HeroMarketingDesc = defaultHeroDesc;
                    model.BrandsMarquee = defaultBrands;
                }
            }
            else
            {
                model.StoreName = !string.IsNullOrWhiteSpace(entity.Heromarketingtext) ? entity.Heromarketingtext : "محلات الأمواج";
                model.StoreDescription = !string.IsNullOrWhiteSpace(entity.Heromarketingdesc) ? entity.Heromarketingdesc : "محلات الأمواج لمعدات الاصطياد والرحلات البحرية بالجملة والتجزئة";
                model.StoreLogoUrl = "/images/al-amwaj-logo.webp";
                model.PriceDisplaySetting = "SymbolAfter";
                model.HeroMarketingText = !string.IsNullOrWhiteSpace(entity.Heromarketingtext) ? entity.Heromarketingtext : defaultHeroText;
                model.HeroMarketingDesc = !string.IsNullOrWhiteSpace(entity.Heromarketingdesc) ? entity.Heromarketingdesc : defaultHeroDesc;
                model.BrandsMarquee = defaultBrands;
            }

            return model;
        }

        public async Task<string> GetCurrencyCodeAsync()
        {
            var settings = await GetSettingsAsync();
            return CurrencyHelper.Normalize(settings.CurrencyCode);
        }

        private void InvalidateCache()
        {
            Interlocked.Increment(ref _cacheVersion);
            _invalidationService.InvalidateStoreSettings();
            _invalidationService.InvalidateHomeShowcase();
        }

        private static FooterSettings ToFooterSettings(StoreSettings settings) => new(
            settings.WhatsAppNumber,
            settings.InstagramLink,
            settings.TwitterLink,
            settings.TikTokLink);

        private static StoreSettings CloneSettings(StoreSettings settings) => new()
        {
            Id = settings.Id,
            StoreName = settings.StoreName,
            StoreDescription = settings.StoreDescription,
            StoreLogoUrl = settings.StoreLogoUrl,
            CurrencyCode = settings.CurrencyCode,
            PriceDisplaySetting = settings.PriceDisplaySetting,
            WhatsAppNumber = settings.WhatsAppNumber,
            ContactEmail = settings.ContactEmail,
            InstagramLink = settings.InstagramLink,
            TwitterLink = settings.TwitterLink,
            TikTokLink = settings.TikTokLink,
            BrandsMarquee = settings.BrandsMarquee,
            FeaturedCategoryId = settings.FeaturedCategoryId,
            HeroMarketingText = settings.HeroMarketingText,
            HeroMarketingDesc = settings.HeroMarketingDesc,
            OmqiPaymentName = settings.OmqiPaymentName,
            OmqiAccountName = settings.OmqiAccountName,
            OmqiAccountNumber = settings.OmqiAccountNumber,
            BusairiPaymentName = settings.BusairiPaymentName,
            BusairiAccountName = settings.BusairiAccountName,
            BusairiAccountNumber = settings.BusairiAccountNumber,
            BinDowalPaymentName = settings.BinDowalPaymentName,
            BinDowalAccountName = settings.BinDowalAccountName,
            BinDowalAccountNumber = settings.BinDowalAccountNumber,
            OtherPaymentName = settings.OtherPaymentName,
            OtherPaymentInstructions = settings.OtherPaymentInstructions,
            AdditionalPaymentMethods = settings.AdditionalPaymentMethods.Select(method => new PaymentMethodSetting
            {
                Id = method.Id,
                Type = method.Type,
                Name = method.Name,
                AccountHolderName = method.AccountHolderName,
                AccountNumber = method.AccountNumber,
                Instructions = method.Instructions,
                IsActive = method.IsActive,
                Delete = method.Delete
            }).ToList()
        };

        private async Task<StoreSettings?> GetExistingSettingsAsync()
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            var settings = await strategy.ExecuteAsync(async () =>
                await _context.Storesettings
                    .AsNoTracking()
                    .OrderBy(settings => settings.Id)
                    .FirstOrDefaultAsync());
            return settings == null ? null : ToModel(settings);
        }

        private async Task UpsertPaymentMethodAsync(
            int settingsId,
            string code,
            string? postedName,
            string fallbackName,
            string? accountHolderName,
            string? accountNumber,
            string? instructions)
        {
            var definition = PaymentMethodDefinitions.First(definition => definition.Code == code);
            var methods = await _context.Paymentmethods
                .Where(method => method.Storesettingsid == settingsId)
                .ToListAsync();
            var method = FindPaymentMethod(methods, code, fallbackName, definition.LegacyType);

            if (method == null)
            {
                method = new Paymentmethod
                {
                    Storesettingsid = settingsId,
                    Isactive = true
                };
                _context.Paymentmethods.Add(method);
            }

            method.Type = code;
            method.Name = NormalizePaymentName(postedName, fallbackName);
            method.Accountholdername = accountHolderName ?? string.Empty;
            method.Accountnumber = accountNumber ?? string.Empty;
            method.Instructions = instructions;
        }

        private static void ApplyPaymentMethods(StoreSettings settings, IReadOnlyCollection<Paymentmethod> paymentMethods)
        {
            var alAmqi = FindPaymentMethod(paymentMethods, "al-amqi", "العمقي", "ExchangeCompany");
            var binDawl = FindPaymentMethod(paymentMethods, "bin-dawl", "بن دول", "Bank");
            var alBasiri = FindPaymentMethod(paymentMethods, "al-basiri", "البسيري", "ExchangeCompany");
            var other = FindPaymentMethod(paymentMethods, "other", "أخرى", "Other");

            settings.OmqiPaymentName = alAmqi?.Name ?? settings.OmqiPaymentName;
            settings.OmqiAccountName = alAmqi?.Accountholdername ?? settings.OmqiAccountName;
            settings.OmqiAccountNumber = alAmqi?.Accountnumber ?? settings.OmqiAccountNumber;
            settings.BinDowalPaymentName = binDawl?.Name ?? settings.BinDowalPaymentName;
            settings.BinDowalAccountName = binDawl?.Accountholdername ?? settings.BinDowalAccountName;
            settings.BinDowalAccountNumber = binDawl?.Accountnumber ?? settings.BinDowalAccountNumber;
            settings.BusairiPaymentName = alBasiri?.Name ?? settings.BusairiPaymentName;
            settings.BusairiAccountName = alBasiri?.Accountholdername ?? settings.BusairiAccountName;
            settings.BusairiAccountNumber = alBasiri?.Accountnumber ?? settings.BusairiAccountNumber;
            settings.OtherPaymentName = other?.Name ?? settings.OtherPaymentName;
            settings.OtherPaymentInstructions = other?.Instructions ?? settings.OtherPaymentInstructions;
            settings.AdditionalPaymentMethods = paymentMethods
                .Where(method => method.Isactive && !IsBuiltInPaymentMethod(method))
                .Select(method => new PaymentMethodSetting
                {
                    Id = method.Id,
                    Type = method.Type,
                    Name = method.Name,
                    AccountHolderName = method.Accountholdername,
                    AccountNumber = method.Accountnumber,
                    Instructions = method.Instructions,
                    IsActive = method.Isactive
                })
                .ToList();
        }

        private static Paymentmethod? FindPaymentMethod(
            IEnumerable<Paymentmethod> paymentMethods,
            string code,
            string name,
            string legacyType)
        {
            return paymentMethods.FirstOrDefault(method =>
                string.Equals(method.Type, code, StringComparison.OrdinalIgnoreCase)
                || string.Equals(method.Type, legacyType, StringComparison.OrdinalIgnoreCase) && method.Name.Contains(name, StringComparison.OrdinalIgnoreCase)
                || method.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
        }

        private async Task SyncAdditionalPaymentMethodsAsync(int settingsId, IEnumerable<PaymentMethodSetting>? postedMethods)
        {
            var existingMethods = await _context.Paymentmethods
                .Where(method => method.Storesettingsid == settingsId)
                .ToListAsync();
            var additionalMethods = existingMethods
                .Where(method => !IsBuiltInPaymentMethod(method))
                .ToList();

            foreach (var postedMethod in postedMethods ?? [])
            {
                var method = postedMethod.Id.HasValue
                    ? additionalMethods.FirstOrDefault(existing => existing.Id == postedMethod.Id.Value)
                    : null;

                if (postedMethod.Delete)
                {
                    if (method != null)
                    {
                        method.Isactive = false;
                    }
                    continue;
                }

                var name = postedMethod.Name?.Trim();
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                if (method == null)
                {
                    method = new Paymentmethod
                    {
                        Storesettingsid = settingsId,
                        Type = CreateCustomPaymentType(),
                        Isactive = true
                    };
                    _context.Paymentmethods.Add(method);
                }

                method.Name = name;
                method.Accountholdername = postedMethod.AccountHolderName?.Trim() ?? string.Empty;
                method.Accountnumber = postedMethod.AccountNumber?.Trim() ?? string.Empty;
                method.Instructions = null;
                method.Isactive = true;
            }
        }

        private static bool IsBuiltInPaymentMethod(Paymentmethod method)
        {
            return PaymentMethodDefinitions.Any(definition =>
                string.Equals(method.Type, definition.Code, StringComparison.OrdinalIgnoreCase)
                || string.Equals(method.Type, definition.LegacyType, StringComparison.OrdinalIgnoreCase) && method.Name.Contains(definition.Name, StringComparison.OrdinalIgnoreCase)
                || method.Name.Contains(definition.Name, StringComparison.OrdinalIgnoreCase));
        }

        private static string CreateCustomPaymentType()
            => $"custom-{Guid.NewGuid():N}"[..39];

        private sealed record PaymentMethodDefinition(string Code, string Name, string LegacyType);

        internal sealed class StoreMetadataPayload
        {
            public string? StoreName { get; set; }
            public string? StoreDescription { get; set; }
            public string? StoreLogoUrl { get; set; }
            public string? PriceDisplaySetting { get; set; }
            public string? HeroMarketingText { get; set; }
            public string? HeroMarketingDesc { get; set; }
            public string? BrandsMarquee { get; set; }
        }
    }
}

