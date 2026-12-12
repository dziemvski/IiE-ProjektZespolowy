using PlaceImageEntity = PodrozeMaleIDuze.Models.Entities.PlaceImage;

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

public sealed record PlaceImageOperationResult(PlaceImageOperationStatus Status, PlaceImageEntity? Image = null);
