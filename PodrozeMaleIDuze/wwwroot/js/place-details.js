
document.addEventListener("DOMContentLoaded", function () {
    const element = document.getElementById("place-details-map");

    if (!element || typeof L === "undefined") {
        return;
    }

    const lat = Number(element.dataset.lat);
    const lon = Number(element.dataset.lon);

    if (!Number.isFinite(lat) || !Number.isFinite(lon)) {
        return;
    }

    const map = L.map(element).setView([lat, lon], 15);

    L.tileLayer(
        "https://tile.openstreetmap.org/{z}/{x}/{y}.png",
        {
            maxZoom: 19,
            attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
        }
    ).addTo(map);

    const popup = document.createElement("span");
    popup.textContent = element.dataset.name;

    L.marker([lat, lon])
        .addTo(map)
        .bindPopup(popup);
});
