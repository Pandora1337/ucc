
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

    public static readonly string DefaultType = "application/octet-stream";
    public static string GetMimeType(string fileName)
    {
        string extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".jpg" => "image/jpeg",
            ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".svg" => "image/svg+xml",
            ".bmp" => "image/bmp",
            ".tiff" => "image/tiff",
            ".ico" => "image/x-icon",

            // Web & Mobile
            ".avif" => "image/avif",
            ".heif" => "image/heif",
            ".heic" => "image/heic",

            //  Specialized
            ".jp2" => "image/jp2",
            ".jxl" => "image/jxl",
            ".psd" => "image/vnd.adobe.photoshop",
            _ => DefaultType
        };
    }
}