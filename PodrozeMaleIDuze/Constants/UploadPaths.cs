namespace PodrozeMaleIDuze.Constants;

public static class UploadPaths
{
    public const string PlaceImagesFolder = "uploads/places";

    public static string PlaceImageUrl(string fileName) =>
        $"/{PlaceImagesFolder}/{Uri.EscapeDataString(fileName)}";
}