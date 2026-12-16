using PodrozeMaleIDuze.Models.ViewModels.Places;

namespace PodrozeMaleIDuze.Services.PlaceImage;

public enum PlaceImageOperationStatus
{
    Success,
    PlaceNotFound,
    ImageNotFound,
    Forbidden,
    EmptyFile,
    FileTooLarge,
    UnsupportedFileType
}

public sealed record PlaceImageOperationResult(PlaceImageOperationStatus Status, PlaceImageViewModel? Image = null);