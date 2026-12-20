namespace PodrozeMaleIDuze.Models.ViewModels.Saved;

public class SavedPlacesViewModel
{
    public List<SavedPlaceItemViewModel> ToVisit { get; set; } = new();
    public List<SavedPlaceItemViewModel> Visited { get; set; } = new();
}

public class SavedPlaceItemViewModel
{
    public int PlaceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string CityName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public bool IsVisited { get; set; }
    public DateTime SavedAt { get; set; }
    public DateTime? VisitedAt { get; set; }
}
