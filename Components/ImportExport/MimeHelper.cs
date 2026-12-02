
namespace ucc.Components.ImportExport;

public class MimeHelper()
{
    public static readonly string DefaultExt = ".bin";
    public static string GetExtension(string type)
    {
        string normalised = type.ToLowerInvariant();
        return normalised switch
        {
            "image/jpeg" => ".jpg",
            "image/jpg" => ".jpg",
            "image/pjpeg" => ".jpg",
            "image/png" => ".png",
            "image/x-png" => ".png",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            "image/svg+xml" => ".svg",
            "image/bmp" => ".bmp",
            "image/tiff" => ".tiff",
            "image/x-icon" => ".ico",

            // Web & Mobile
            "image/avif" => ".avif",
            "image/heif" => ".heif",
            "image/heif-sequence" => ".heif",
            "image/heic" => ".heic",
            "image/heic-sequence" => ".heic",

            //  Specialized
            "image/vnd.microsoft.icon" => ".ico",
            "image/jp2" => ".jp2",
            "image/jxl" => ".jxl",
            "image/vnd.adobe.photoshop" => ".psd",
            _ => DefaultExt
        };
    }
}