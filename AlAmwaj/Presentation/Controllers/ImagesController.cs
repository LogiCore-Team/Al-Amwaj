using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using AlAmwaj.Core.Capabilities;
using ImageStorage = AlAmwaj.Infrastructure.External.Storage.Image;
namespace AlAmwaj.Presentation.Controllers;

[ApiController]
public sealed class ImagesController : ControllerBase
{
    private readonly ImageStorage _imageStorage;
    private readonly ICapabilityEvaluator _capabilityEvaluator;
    private readonly IWebHostEnvironment _environment;

    public ImagesController(
        ImageStorage imageStorage,
        ICapabilityEvaluator capabilityEvaluator,
        IWebHostEnvironment environment)
    {
        _imageStorage = imageStorage;
        _capabilityEvaluator = capabilityEvaluator;
        _environment = environment;
    }

    [HttpGet("/images/{imageType}/{fileName}")]
    public IActionResult Get(string imageType, string fileName)
    {
        if (string.Equals(imageType, "categories", StringComparison.OrdinalIgnoreCase) &&
            !_capabilityEvaluator.IsFeatureEnabled(CapabilityFeatureCodes.CategoryImages))
        {
            return ServePlaceholderOrNotFound();
        }

        if (!_imageStorage.TryOpenImage(
                imageType,
                fileName,
                out var stream,
                out var contentType,
                out var lastModifiedUtc,
                out var fileLength) ||
            stream == null)
        {
            return ServePlaceholderOrNotFound();
        }

        if (HttpContext != null)
        {
            Response.Headers.CacheControl = "public, max-age=2592000, stale-while-revalidate=86400";
        }

        var entityTag = new EntityTagHeaderValue($"\"{lastModifiedUtc.Ticks:x}-{fileLength:x}\"");
        return File(stream, contentType, lastModifiedUtc, entityTag, enableRangeProcessing: true);
    }

    private IActionResult ServePlaceholderOrNotFound()
    {
        var placeholderPath = Path.Combine(_environment.WebRootPath, "images", "amwaj-placeholder.webp");
        if (System.IO.File.Exists(placeholderPath))
        {
            if (HttpContext != null)
            {
                Response.Headers.CacheControl = "public, max-age=86400, stale-while-revalidate=86400";
            }
            return PhysicalFile(placeholderPath, "image/webp");
        }

        return NotFound();
    }
}

