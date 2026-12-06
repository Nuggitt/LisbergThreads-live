using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Platform;

namespace LisbergThreads.Studio.Services;

// Photos from the camera or gallery become JPEGs of at most 2000 px before upload. The S24 can save
// photos as HEIC and well above 5 MB; the API only accepts JPG/PNG/WebP up to 5 MB.
// Re-encoding also removes EXIF data such as the photo's GPS position.
public sealed class ProductImageService(StudioApi api)
{
    private const int MaxSize = 2000;
    private const int MaxUploadBytes = 5 * 1024 * 1024;

    // onProgress receives (current, total) before each upload, so the page can show how far it has come.
    public async Task<IReadOnlyList<string>> PickAndUploadAsync(int limit, Action<int, int>? onProgress = null)
    {
        var files = (await MediaPicker.Default.PickPhotosAsync(CreateOptions(limit)) ?? []).Take(limit).ToList();
        var urls = new List<string>();
        for (var i = 0; i < files.Count; i++)
        {
            onProgress?.Invoke(i + 1, files.Count);
            urls.Add(await UploadAsync(files[i]));
        }
        return urls;
    }

    public async Task<string?> CaptureAndUploadAsync()
    {
        if (!MediaPicker.Default.IsCaptureSupported)
            throw new ApiException("Kameraet er ikke tilgængeligt på denne enhed.");
        var file = await MediaPicker.Default.CapturePhotoAsync(CreateOptions(1));
        return file is null ? null : await UploadAsync(file);
    }

    private static MediaPickerOptions CreateOptions(int limit) => new()
    {
        Title = "Vælg produktbilleder",
        SelectionLimit = limit,
        MaximumWidth = MaxSize,
        MaximumHeight = MaxSize,
        RotateImage = true,
        PreserveMetaData = false
    };

    private async Task<string> UploadAsync(FileResult file)
    {
        byte[] jpeg;
        try
        {
            await using var stream = await file.OpenReadAsync();
            jpeg = await ToJpegAsync(stream);
        }
        catch (Exception exception) when (exception is not ApiException)
        {
            throw new ApiException("Billedet kunne ikke læses. Vælg et andet billede.");
        }

        if (jpeg.Length > MaxUploadBytes)
            throw new ApiException("Billedet fylder over 5 MB efter komprimering. Vælg et andet billede.");
        return await api.UploadProductImageAsync(jpeg, $"{Guid.NewGuid():N}.jpg");
    }

    private static async Task<byte[]> ToJpegAsync(Stream stream)
    {
        using var image = PlatformImage.FromStream(stream);
        using var resized = image.Width > MaxSize || image.Height > MaxSize ? image.Downsize(MaxSize) : null;
        using var output = new MemoryStream();
        await (resized ?? image).SaveAsync(output, ImageFormat.Jpeg, 0.85f);
        return output.ToArray();
    }
}
