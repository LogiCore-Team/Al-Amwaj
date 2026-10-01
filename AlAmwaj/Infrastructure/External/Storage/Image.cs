using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SkiaSharp;
namespace AlAmwaj.Infrastructure.External.Storage;

public sealed class Image
{
    public const long ProductMaximumOutputBytes = 80 * 1024;
    public const int ProductMaximumDimension = 600;
    public const long CategoryMaximumOutputBytes = 80 * 1024;
    public const int CategoryMaximumDimension = 600;
    private static readonly HashSet<string> UploadExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    private static readonly HashSet<string> ServedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".jfif", ".png", ".webp" };

    private static readonly HashSet<string> AllowedFolders =
        new(StringComparer.OrdinalIgnoreCase) { "products", "categories", "hero", "banners", "logo" };

    private const long MaxFileSize = 5 * 1024 * 1024;
    private readonly string _imagesRoot;
    private readonly string _productQuarantineRoot;
    private readonly ImageProcessingOptions _options;
    private readonly ILogger<Image>? _logger;

    public Image(
        IWebHostEnvironment environment,
        IOptions<ImageProcessingOptions>? options = null,
        ILogger<Image>? logger = null)
    {
        _imagesRoot = Path.Combine(environment.ContentRootPath, "App_Data", "images");
        _productQuarantineRoot = Path.Combine(environment.ContentRootPath, "App_Data", "image-quarantine", "products");
        _options = options?.Value ?? new ImageProcessingOptions();
        _logger = logger;
    }

    public async Task<string?> UploadImage(IFormFile? imageFile, string subFolder)
    {
        if (imageFile == null || imageFile.Length == 0 || GetValidationError(imageFile) != null)
            return null;

        if (imageFile.Length > _options.MaxUploadBytes)
        {
            _logger?.LogWarning("Upload rejected: image size {Size} bytes exceeds maximum {Max} bytes.", imageFile.Length, _options.MaxUploadBytes);
            return null;
        }

        if (!AllowedFolders.Contains(subFolder))
        {
            _logger?.LogWarning("Upload rejected: unsupported subFolder '{SubFolder}'.", subFolder);
            return null;
        }

        var directory = GetImageDirectory(subFolder);
        Directory.CreateDirectory(directory);

        try
        {
            // 1. Read input stream into memory safely
            await using var inputStream = imageFile.OpenReadStream();
            using var memoryStream = new MemoryStream();
            await inputStream.CopyToAsync(memoryStream);
            var imageBytes = memoryStream.ToArray();

            // 2. Validate actual binary image signature using SkiaSharp codec
            using var skData = SKData.CreateCopy(imageBytes);
            using var codec = SKCodec.Create(skData);
            if (codec == null)
            {
                _logger?.LogWarning("Upload rejected: file content does not represent a valid supported image.");
                return null;
            }

            var format = codec.EncodedFormat;
            if (format is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            {
                _logger?.LogWarning("Upload rejected: encoded image format {Format} is not allowed.", format);
                return null;
            }

            if (codec.Info.Width <= 0 || codec.Info.Height <= 0 ||
                codec.Info.Width > 12000 || codec.Info.Height > 12000 ||
                (long)codec.Info.Width * codec.Info.Height > 40_000_000)
            {
                _logger?.LogWarning(
                    "Upload rejected: decoded dimensions {Width}x{Height} are unsafe.",
                    codec.Info.Width,
                    codec.Info.Height);
                return null;
            }

            // 3. Decode bitmap safely
            using var originalBitmap = SKBitmap.Decode(skData);
            if (originalBitmap == null || originalBitmap.Width <= 0 || originalBitmap.Height <= 0)
            {
                _logger?.LogWarning("Upload rejected: decoded bitmap is empty or corrupted.");
                return null;
            }

            // 4. Resolve dimension limits
            var configuredLimit = ResolveDimensionLimit(subFolder);
            var limit = subFolder.Equals("categories", StringComparison.OrdinalIgnoreCase)
                ? new ImageDimensionLimit(
                    Math.Min(configuredLimit.MaxWidth, CategoryMaximumDimension),
                    Math.Min(configuredLimit.MaxHeight, CategoryMaximumDimension))
                : configuredLimit;

            // 5. Proportional dimension calculation:
            // - Preserves aspect ratio
            // - No crop, no stretch, no padding
            // - No upscale (if smaller than max, preserves original size)
            int targetWidth = originalBitmap.Width;
            int targetHeight = originalBitmap.Height;

            if (originalBitmap.Width > limit.MaxWidth || originalBitmap.Height > limit.MaxHeight)
            {
                float ratioX = (float)limit.MaxWidth / originalBitmap.Width;
                float ratioY = (float)limit.MaxHeight / originalBitmap.Height;
                float ratio = Math.Min(ratioX, ratioY);

                targetWidth = Math.Max(1, (int)Math.Round(originalBitmap.Width * ratio));
                targetHeight = Math.Max(1, (int)Math.Round(originalBitmap.Height * ratio));
            }

            SKBitmap toEncode = originalBitmap;
            SKBitmap? resizedBitmap = null;

            try
            {
                if (targetWidth != originalBitmap.Width || targetHeight != originalBitmap.Height)
                {
                    // Preserve color type and alpha transparency channel
                    var resizeInfo = new SKImageInfo(targetWidth, targetHeight, originalBitmap.ColorType, originalBitmap.AlphaType);
                    resizedBitmap = originalBitmap.Resize(resizeInfo, SKFilterQuality.High);
                    if (resizedBitmap == null)
                    {
                        _logger?.LogWarning("Upload rejected: image resize operation failed.");
                        return null;
                    }

                    toEncode = resizedBitmap;
                }

                // 6. Encode to WebP. Category output must satisfy the binding 80KB budget.
                using var skImage = SKImage.FromBitmap(toEncode);
                byte[]? encodedBytes = null;
                if (subFolder.Equals("categories", StringComparison.OrdinalIgnoreCase))
                {
                    for (var quality = Math.Min(_options.WebpQuality, 82); quality >= 42; quality -= 8)
                    {
                        using var candidate = skImage.Encode(SKEncodedImageFormat.Webp, quality);
                        if (candidate == null || candidate.IsEmpty || candidate.Size > CategoryMaximumOutputBytes)
                            continue;

                        encodedBytes = candidate.ToArray();
                        break;
                    }
                }
                else
                {
                    using var candidate = skImage.Encode(SKEncodedImageFormat.Webp, _options.WebpQuality);
                    if (candidate != null && !candidate.IsEmpty)
                        encodedBytes = candidate.ToArray();
                }

                if (encodedBytes == null)
                {
                    _logger?.LogWarning(
                        "Image encoding failed or could not satisfy the output budget for {SubFolder}.",
                        subFolder);
                    return null;
                }

                // 7. Save with safe unique GUID name and .webp extension
                var uniqueFileName = $"{Guid.NewGuid():N}.webp";
                var filePath = Path.Combine(directory, uniqueFileName);

                await using (var fileStream = new FileStream(
                    filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81_920,
                    FileOptions.Asynchronous | FileOptions.SequentialScan))
                {
                    await fileStream.WriteAsync(encodedBytes);
                }

                _logger?.LogInformation(
                    "Image optimized: {FileName} ({OriginalW}x{OriginalH} -> {TargetW}x{TargetH}, {OriginalBytes}B -> {OptimizedBytes}B)",
                    uniqueFileName, originalBitmap.Width, originalBitmap.Height, targetWidth, targetHeight, imageFile.Length, encodedBytes.Length);

                return uniqueFileName;
            }
            finally
            {
                resizedBitmap?.Dispose();
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Unexpected error occurred while optimizing uploaded image for {SubFolder}.", subFolder);
            return null;
        }
    }

    public async Task<ProductImagePreparationResult> PrepareProductImageAsync(
        IFormFile? imageFile,
        CancellationToken cancellationToken = default)
    {
        if (imageFile == null || imageFile.Length == 0)
            return ProductImagePreparationResult.Failure("اختر صورة للمنتج.");

        if (_options.MaxUploadBytes <= 0 || imageFile.Length > _options.MaxUploadBytes)
            return ProductImagePreparationResult.Failure("يتجاوز حجم ملف المصدر الحد الآمن المسموح به.");

        if (!UploadExtensions.Contains(Path.GetExtension(imageFile.FileName)))
            return ProductImagePreparationResult.Failure("صيغة الصورة غير مدعومة. استخدم JPG أو PNG أو WebP.");

        try
        {
            await using var input = imageFile.OpenReadStream();
            using var buffer = new MemoryStream();
            await input.CopyToAsync(buffer, cancellationToken);
            using var source = SKData.CreateCopy(buffer.ToArray());
            using var codec = SKCodec.Create(source);
            if (codec == null || codec.EncodedFormat is not (
                    SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            {
                return ProductImagePreparationResult.Failure("محتوى الملف ليس صورة صالحة بصيغة مدعومة.");
            }

            if (codec.Info.Width <= 0 || codec.Info.Height <= 0 ||
                codec.Info.Width > 12000 || codec.Info.Height > 12000 ||
                (long)codec.Info.Width * codec.Info.Height > 40_000_000)
            {
                return ProductImagePreparationResult.Failure("أبعاد الصورة غير آمنة للمعالجة.");
            }

            using var original = SKBitmap.Decode(source);
            if (original == null || original.Width <= 0 || original.Height <= 0)
            {
                return ProductImagePreparationResult.Failure("تعذر قراءة الصورة أو أن أبعادها غير آمنة.");
            }

            var ratio = Math.Min(1f, Math.Min(
                (float)ProductMaximumDimension / original.Width,
                (float)ProductMaximumDimension / original.Height));
            var width = Math.Max(1, (int)Math.Round(original.Width * ratio));
            var height = Math.Max(1, (int)Math.Round(original.Height * ratio));
            using var resized = width == original.Width && height == original.Height
                ? null
                : original.Resize(new SKImageInfo(width, height, original.ColorType, original.AlphaType), SKFilterQuality.High);
            if ((width != original.Width || height != original.Height) && resized == null)
                return ProductImagePreparationResult.Failure("تعذر تغيير أبعاد الصورة بأمان.");

            var bitmap = resized ?? original;
            using var rendered = SKImage.FromBitmap(bitmap);

            for (var quality = Math.Min(_options.WebpQuality, 82); quality >= 42; quality -= 8)
            {
                using var encoded = rendered.Encode(SKEncodedImageFormat.Webp, quality);
                if (encoded == null || encoded.IsEmpty)
                    continue;

                if (encoded.Size <= ProductMaximumOutputBytes)
                {
                    var fileName = $"{Guid.NewGuid():N}.webp";
                    return ProductImagePreparationResult.Success(
                        new PreparedProductImage(fileName, encoded.ToArray()));
                }
            }

            return ProductImagePreparationResult.Failure("تعذر ضغط الصورة إلى 80 كيلوبايت مع الحفاظ على جودة مقبولة.");
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "Product image preparation failed for {FileName}.", imageFile.FileName);
            return ProductImagePreparationResult.Failure("تعذر معالجة الصورة. تحقق من الملف وحاول مرة أخرى.");
        }
    }

    public async Task SavePreparedProductImageAsync(
        PreparedProductImage image,
        CancellationToken cancellationToken = default)
    {
        var directory = GetImageDirectory("products");
        Directory.CreateDirectory(directory);
        var filePath = Path.Combine(directory, image.FileName);
        await using var output = new FileStream(
            filePath, FileMode.Create, FileAccess.Write, FileShare.None, 81_920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        await output.WriteAsync(image.Content, cancellationToken);
    }

    private ImageDimensionLimit ResolveDimensionLimit(string subFolder)
    {
        return subFolder.ToLowerInvariant() switch
        {
            "categories" => _options.CategoryDimensions,
            "hero" or "banners" => _options.HeroDimensions,
            "logo" => new ImageDimensionLimit(500, 500),
            _ => _options.ProductDimensions
        };
    }

    public static string? GetValidationError(IFormFile? imageFile)
    {
        if (imageFile == null || imageFile.Length == 0)
            return null;

        if (imageFile.Length > MaxFileSize)
            return "يجب ألا يتجاوز حجم الصورة 5 ميجابايت.";

        var extension = Path.GetExtension(imageFile.FileName);
        return UploadExtensions.Contains(extension)
            ? null
            : "صيغة الصورة غير مدعومة. استخدم صورة بصيغة مدعومة.";
    }

    public async Task<string?> UpdateImage(
        IFormFile? imageFile,
        string subFolder,
        string existingImage)
    {
        var uniqueFileName = await UploadImage(imageFile, subFolder);
        return uniqueFileName == null ? null : $"/images/{subFolder}/{uniqueFileName}";
    }

    public bool DeleteImage(string subFolder, string? storedReference)
    {
        var fileName = ExtractSafeFileName(storedReference);
        if (fileName == null)
            return false;

        var filePath = Path.Combine(GetImageDirectory(subFolder), fileName);
        if (!File.Exists(filePath))
            return false;

        File.Delete(filePath);
        return true;
    }

    public ProductImageStorageResult QuarantineProductImages(Guid snapshotId, IEnumerable<string> imageReferences)
    {
        var files = ResolveProductFiles(imageReferences, GetImageDirectory("products"), requireExisting: false);
        if (files.Error != null)
            return ProductImageStorageResult.Failure(files.Error);

        var destination = GetProductQuarantineDirectory(snapshotId);
        if (Directory.Exists(destination))
            return ProductImageStorageResult.Failure("A quarantine set already exists for this snapshot.");

        var moved = new List<(string Source, string Destination)>();
        try
        {
            if (files.Files.Count > 0)
            {
                Directory.CreateDirectory(destination);
                foreach (var file in files.Files)
                {
                    var target = Path.Combine(destination, Path.GetFileName(file));
                    File.Move(file, target);
                    moved.Add((file, target));
                }
            }

            return ProductImageStorageResult.Success;
        }
        catch (Exception exception)
        {
            RollBackMoves(moved);
            TryDeleteEmptyDirectory(destination);
            _logger?.LogError(exception, "Failed to quarantine Product images for snapshot {SnapshotId}.", snapshotId);
            return ProductImageStorageResult.Failure("Product image quarantine failed.");
        }
    }

    public ProductImageStorageResult RestoreQuarantinedProductImages(Guid snapshotId, IEnumerable<string> imageReferences)
    {
        var source = GetProductQuarantineDirectory(snapshotId);
        var files = ResolveProductFiles(imageReferences, source, requireExisting: false);
        if (files.Error != null)
            return ProductImageStorageResult.Failure(files.Error);

        var activeDirectory = GetImageDirectory("products");
        Directory.CreateDirectory(activeDirectory);
        if (files.Files.Any(file => File.Exists(Path.Combine(activeDirectory, Path.GetFileName(file)))))
            return ProductImageStorageResult.Failure("An active Product image already uses a required file name.");

        var moved = new List<(string Source, string Destination)>();
        try
        {
            foreach (var file in files.Files)
            {
                var target = Path.Combine(activeDirectory, Path.GetFileName(file));
                File.Move(file, target);
                moved.Add((file, target));
            }

            TryDeleteEmptyDirectory(source);
            return ProductImageStorageResult.Success;
        }
        catch (Exception exception)
        {
            RollBackMoves(moved);
            _logger?.LogError(exception, "Failed to restore Product images for snapshot {SnapshotId}.", snapshotId);
            return ProductImageStorageResult.Failure("Product image restoration failed.");
        }
    }

    public bool ProductQuarantineContains(Guid snapshotId, IEnumerable<string> imageReferences) =>
        ResolveProductFiles(imageReferences, GetProductQuarantineDirectory(snapshotId), requireExisting: false).Error == null;

    public ProductImageStorageResult RollBackProductQuarantine(Guid snapshotId, IEnumerable<string> imageReferences) =>
        RestoreQuarantinedProductImages(snapshotId, imageReferences);

    public ProductImageStorageResult RequarantineRestoredProductImages(Guid snapshotId, IEnumerable<string> imageReferences) =>
        QuarantineProductImages(snapshotId, imageReferences);

    public bool DeleteProductQuarantine(Guid snapshotId)
    {
        var directory = GetProductQuarantineDirectory(snapshotId);
        try
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
            return true;
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "Failed to delete Product quarantine for snapshot {SnapshotId}.", snapshotId);
            return false;
        }
    }

    public bool TryOpenImage(
        string subFolder,
        string fileName,
        out FileStream? stream,
        out string contentType)
    {
        return TryOpenImage(subFolder, fileName, out stream, out contentType, out _, out _);
    }

    public bool TryOpenImage(
        string subFolder,
        string fileName,
        out FileStream? stream,
        out string contentType,
        out DateTimeOffset lastModifiedUtc,
        out long fileLength)
    {
        stream = null;
        contentType = "application/octet-stream";
        lastModifiedUtc = default;
        fileLength = 0;

        if (!AllowedFolders.Contains(subFolder) || !IsSafeFileName(fileName))
            return false;

        contentType = GetContentType(fileName);
        if (contentType == "application/octet-stream")
            return false;

        var filePath = Path.Combine(GetImageDirectory(subFolder), fileName);
        var fileInfo = new FileInfo(filePath);
        if (!fileInfo.Exists)
            return false;

        lastModifiedUtc = new DateTimeOffset(fileInfo.LastWriteTimeUtc);
        fileLength = fileInfo.Length;

        stream = new FileStream(
            filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81_920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return true;
    }

    private string GetImageDirectory(string subFolder)
    {
        if (!AllowedFolders.Contains(subFolder))
            throw new ArgumentException("Unsupported image folder.", nameof(subFolder));

        return Path.Combine(_imagesRoot, subFolder.ToLowerInvariant());
    }

    private string GetProductQuarantineDirectory(Guid snapshotId) =>
        Path.Combine(_productQuarantineRoot, snapshotId.ToString("N"));

    private (IReadOnlyList<string> Files, string? Error) ResolveProductFiles(
        IEnumerable<string> imageReferences,
        string directory,
        bool requireExisting = false)
    {
        var references = imageReferences.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (references.Count > 3)
            return ([], "A Product must not have more than three image files.");

        if (references.Count == 0)
            return ([], null);

        var files = new List<string>();
        foreach (var reference in references)
        {
            var fileName = ExtractSafeFileName(reference);
            if (fileName == null)
                return ([], "A Product image reference is unsafe.");

            var path = Path.Combine(directory, fileName);
            if (File.Exists(path))
            {
                files.Add(path);
            }
            else if (requireExisting)
            {
                return ([], "A required Product image file is missing.");
            }
            else
            {
                _logger?.LogInformation("Product image file '{FileName}' was not found in '{Directory}'; skipping quarantine move.", fileName, directory);
            }
        }

        return (files, null);
    }

    private static void RollBackMoves(IEnumerable<(string Source, string Destination)> moves)
    {
        foreach (var move in moves.Reverse())
        {
            try
            {
                if (File.Exists(move.Destination) && !File.Exists(move.Source))
                    File.Move(move.Destination, move.Source);
            }
            catch
            {
                // The caller receives failure and logs the primary exception. Best-effort compensation continues.
            }
        }
    }

    private static void TryDeleteEmptyDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory) && !Directory.EnumerateFileSystemEntries(directory).Any())
                Directory.Delete(directory);
        }
        catch
        {
            // An empty quarantine directory is harmless and can be removed by retention cleanup.
        }
    }

    private static string? ExtractSafeFileName(string? storedReference)
    {
        if (string.IsNullOrWhiteSpace(storedReference))
            return null;

        var normalized = storedReference.Replace('\\', '/');
        var fileName = normalized[(normalized.LastIndexOf('/') + 1)..];
        return IsSafeFileName(fileName) ? fileName : null;
    }

    private static bool IsSafeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName is "." or "..")
            return false;

        if (fileName.Contains('/') || fileName.Contains('\\') ||
            fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return false;

        return ServedExtensions.Contains(Path.GetExtension(fileName));
    }

    private static string GetContentType(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" or ".jfif" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
}

public sealed record PreparedProductImage(string FileName, byte[] Content)
{
    public string ImageReference => $"/images/products/{FileName}";
}

public sealed record ProductImagePreparationResult(PreparedProductImage? Image, string? Error)
{
    public static ProductImagePreparationResult Success(PreparedProductImage image) => new(image, null);
    public static ProductImagePreparationResult Failure(string error) => new(null, error);
}

public sealed record ProductImageStorageResult(bool Succeeded, string? Error)
{
    public static ProductImageStorageResult Success { get; } = new(true, null);
    public static ProductImageStorageResult Failure(string error) => new(false, error);
}

