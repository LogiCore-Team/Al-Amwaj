using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using AlAmwaj.Filters;
using AlAmwaj.Models;
using AlAmwaj.Services;
using AlAmwaj.Core.Capabilities;
namespace AlAmwaj.Presentation.Controllers.Admin;

    [Area("Admin")]
    [Authorize(Roles = "Admin,Developer")]
    [ServiceFilter(typeof(SiteStatusFilterAdmin))]
    public class SettingsController : Controller
    {
        private readonly StoreSettingsService _settingsService;
        private readonly NeondbContext _context;
        private readonly ILogger<SettingsController> _logger;
        private readonly ICapabilityEvaluator _capabilityEvaluator;
        private readonly AlAmwaj.Infrastructure.External.Storage.Image _imageStorage;

        public SettingsController(
            StoreSettingsService settingsService,
            NeondbContext context,
            ILogger<SettingsController> logger,
            ICapabilityEvaluator capabilityEvaluator,
            AlAmwaj.Infrastructure.External.Storage.Image imageStorage)
        {
            _settingsService = settingsService;
            _context = context;
            _logger = logger;
            _capabilityEvaluator = capabilityEvaluator;
            _imageStorage = imageStorage;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!IsSettingsEnabled())
            {
                return Forbid();
            }

            var settings = await _settingsService.GetSettingsAsync(bypassCache: true);
            return View(settings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(StoreSettings settings)
        {
            if (!IsSettingsEnabled())
            {
                return Forbid();
            }

            // Fetch the current saved settings from DB to get trusted old image paths
            var existingSettings = await _settingsService.GetSettingsAsync(bypassCache: true);
            var oldImagePaths = new List<string>();

            // Process any uploaded store logo image (auto WebP conversion & dimension limit)
            var logoFile = Request.Form.Files["storeLogoFile"];
            if (logoFile != null && logoFile.Length > 0)
            {
                var validationError = AlAmwaj.Infrastructure.External.Storage.Image.GetValidationError(logoFile);
                if (validationError != null)
                {
                    ModelState.AddModelError(nameof(settings.StoreLogoUrl), validationError);
                }
                else
                {
                    var uploadedLogoName = await _imageStorage.UploadImage(logoFile, "logo");
                    if (uploadedLogoName != null)
                    {
                        var trustedOldLogo = existingSettings?.StoreLogoUrl;
                        if (!string.IsNullOrWhiteSpace(trustedOldLogo) && trustedOldLogo.StartsWith("/images/logo/", StringComparison.OrdinalIgnoreCase))
                        {
                            oldImagePaths.Add(trustedOldLogo);
                        }
                        settings.StoreLogoUrl = $"/images/logo/{uploadedLogoName}";
                    }
                    else
                    {
                        ModelState.AddModelError(nameof(settings.StoreLogoUrl), "تعذر معالجة وضغط الشعار بصيغة WebP. تأكد من أن الملف صورة صالحة.");
                    }
                }
            }

            // Process any uploaded hero slide images (auto WebP conversion & dimension limit)
            if (settings.HeroSlides != null)
            {
                for (int i = 0; i < settings.HeroSlides.Count; i++)
                {
                    // Validate CtaHref scheme to prevent javascript: URI injection (Stored XSS)
                    var ctaHref = settings.HeroSlides[i].CtaHref?.Trim();
                    if (!string.IsNullOrWhiteSpace(ctaHref)
                        && !ctaHref.StartsWith('/')
                        && !ctaHref.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                        && !ctaHref.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        settings.HeroSlides[i].CtaHref = "/Products";
                    }

                    var file = Request.Form.Files[$"slideImage_{i}"];
                    if (file != null && file.Length > 0)
                    {
                        var validationError = AlAmwaj.Infrastructure.External.Storage.Image.GetValidationError(file);
                        if (validationError != null)
                        {
                            ModelState.AddModelError($"HeroSlides[{i}].ImageUrl", validationError);
                            continue;
                        }

                        var uploadedFileName = await _imageStorage.UploadImage(file, "hero");
                        if (uploadedFileName != null)
                        {
                            // Track old image path from DB (not from client form) for deferred deletion
                            var trustedOldImage = existingSettings?.HeroSlides?.ElementAtOrDefault(i)?.ImageUrl;
                            if (!string.IsNullOrWhiteSpace(trustedOldImage) && trustedOldImage.StartsWith("/images/hero/", StringComparison.OrdinalIgnoreCase))
                            {
                                oldImagePaths.Add(trustedOldImage);
                            }
                            settings.HeroSlides[i].ImageUrl = $"/images/hero/{uploadedFileName}";
                        }
                        else
                        {
                            ModelState.AddModelError($"HeroSlides[{i}].ImageUrl", "تعذر معالجة وضغط الصورة بصيغة WebP. تأكد من أن الملف صورة صالحة.");
                        }
                    }
                }

                // Sync backward-compatible fields with first slide if available
                if (settings.HeroSlides.Count > 0)
                {
                    var firstSlide = settings.HeroSlides[0];
                    if (!string.IsNullOrWhiteSpace(firstSlide.PillText))
                        settings.HeroMarketingText = firstSlide.PillText;
                    if (!string.IsNullOrWhiteSpace(firstSlide.Description))
                        settings.HeroMarketingDesc = firstSlide.Description;
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _settingsService.SaveSettingsAsync(settings);

                    // Only delete old images AFTER successful save to prevent data corruption
                    foreach (var oldImage in oldImagePaths)
                    {
                        try 
                        {
                            var folder = oldImage.StartsWith("/images/logo/", StringComparison.OrdinalIgnoreCase) ? "logo" : "hero";
                            _imageStorage.DeleteImage(folder, oldImage); 
                        }
                        catch (Exception ex) { _logger.LogWarning(ex, "Failed to delete old image: {OldImage}", oldImage); }
                    }

                    _logger.LogInformation("Store settings were updated successfully for settings row {SettingsId}.", settings.Id);
                    TempData["Success"] = "تم حفظ الإعدادات وشرائح الهيرو بنجاح.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to save store settings for settings row {SettingsId}.", settings.Id);
                    TempData["Error"] = "تعذر حفظ الإعدادات حاليا. تأكد من الاتصال بقاعدة البيانات ثم حاول مرة أخرى.";
                }
            }
            else
            {
                var modelErrors = ModelState
                    .Where(entry => entry.Value?.Errors.Count > 0)
                    .Select(entry => $"{entry.Key}: {string.Join(" | ", entry.Value!.Errors.Select(error => error.ErrorMessage))}")
                    .ToList();
                _logger.LogWarning("Store settings were not saved because ModelState is invalid: {ModelErrors}", string.Join("; ", modelErrors));
                TempData["Error"] = "لم يتم حفظ الإعدادات. راجع الحقول وحاول مرة أخرى.";
            }

            return View(settings);
        }

        private bool IsSettingsEnabled() =>
            _capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.StoreSettings);
    }

