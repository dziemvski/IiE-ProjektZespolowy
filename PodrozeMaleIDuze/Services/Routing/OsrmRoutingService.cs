using System.Globalization;
using System.Text.Json;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Models.ViewModels.Trips;

namespace PodrozeMaleIDuze.Services.Routing;

public class OsrmRoutingService(HttpClient http, IConfiguration config, ILogger<OsrmRoutingService> logger)
    : IRoutingService
{
    public async Task<RouteResultViewModel?> GetRouteAsync(IReadOnlyList<(double Lat, double Lng)> points, string mode)
    {
        if (points.Count < 2)
            return null;

        var baseUrl = config[$"Osrm:{mode}"] ?? config[$"Osrm:{RouteModes.Foot}"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            logger.LogError("Brak adresu OSRM w konfiguracji (sekcja Osrm)");
            return null;
        }

        var coords = string.Join(";", points.Select(p =>
            string.Create(CultureInfo.InvariantCulture, $"{p.Lng},{p.Lat}")));

        var url = $"{baseUrl.TrimEnd('/')}/route/v1/driving/{coords}?overview=full&geometries=geojson";

        try
        {
            using var response = await http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("OSRM zwrócił {StatusCode} ({Mode})", (int)response.StatusCode, mode);
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);
            var root = doc.RootElement;

            if (root.GetProperty("code").GetString() != "Ok")
                return null;

            var route = root.GetProperty("routes")[0];

            return new RouteResultViewModel
            {
                DistanceKm = Math.Round(route.GetProperty("distance").GetDouble() / 1000, 1),
                DurationMin = (int)Math.Round(route.GetProperty("duration").GetDouble() / 60),
                LegsKm = route.GetProperty("legs").EnumerateArray()
                    .Select(leg => Math.Round(leg.GetProperty("distance").GetDouble() / 1000, 1))
                    .ToList(),
                Coordinates = route.GetProperty("geometry").GetProperty("coordinates").EnumerateArray()
                    .Select(c => new[] { c[1].GetDouble(), c[0].GetDouble() })
                    .ToList()
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException
                                       or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            logger.LogWarning(ex, "Nie udało się pobrać trasy z OSRM ({Mode})", mode);
            return null;
        }
    }
}