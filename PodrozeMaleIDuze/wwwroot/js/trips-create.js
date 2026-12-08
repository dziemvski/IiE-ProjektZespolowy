document.addEventListener("DOMContentLoaded", () => {
    const places = window.__CREATE_PLACES__ || [];
    let selectedIds = [...(window.__INITIAL_SELECTED__ || [])];
    let source = "all";
    let searchQuery = "";
    let route = null;

    const catalogList = document.getElementById("places-catalog-list");
    const stopsList = document.getElementById("selected-stops-list");
    const hiddenInputsContainer = document.getElementById("hidden-selected-inputs");
    const searchInput = document.getElementById("place-search-input");
    const sourceButtons = document.querySelectorAll(".source-btn");
    const routeBtn = document.getElementById("btn-compute-route");
    const routeErr = document.getElementById("route-error-msg");
    const form = document.getElementById("create-trip-form");
    const nameInput = document.getElementById("input-trip-name");
    const token = form.querySelector('input[name="__RequestVerificationToken"]').value;

    const map = L.map("create-map");
    L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 19,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
    }).addTo(map);

    const markersLayer = L.layerGroup().addTo(map);
    const previewLine = L.polyline([], {color: "#6B6F6C", weight: 2, dashArray: "6 6", opacity: 0.8}).addTo(map);
    const routeShadow = L.polyline([], {color: "#1C2321", weight: 10, opacity: 0.12}).addTo(map);
    const routeLine = L.polyline([], {color: "#E08A3C", weight: 4.5}).addTo(map);

    if (places.length > 0) {
        map.fitBounds(places.map((p) => [p.latitude, p.longitude]), {padding: [40, 40], maxZoom: 15});
    } else {
        map.setView([52.07, 19.48], 6);
    }

    function byId(id) {
        return places.find((p) => p.id === id);
    }

    function togglePlace(id) {
        if (selectedIds.includes(id)) {
            selectedIds = selectedIds.filter((x) => x !== id);
        } else {
            selectedIds.push(id);
        }
        route = null;
        render();
    }

    function movePlace(index, delta) {
        const target = index + delta;
        if (target < 0 || target >= selectedIds.length) return;
        const copy = [...selectedIds];
        [copy[index], copy[target]] = [copy[target], copy[index]];
        selectedIds = copy;
        route = null;
        render();
    }

    function formatDuration(mins) {
        return mins >= 60 ? `${Math.floor(mins / 60)} h ${mins % 60} min` : `${mins} min`;
    }

    function render() {
        const selectedPlaces = selectedIds.map(byId).filter(Boolean);

        hiddenInputsContainer.innerHTML = "";
        selectedPlaces.forEach((p, i) => {
            const inp = document.createElement("input");
            inp.type = "hidden";
            inp.name = `SelectedPlaceIds[${i}]`;
            inp.value = p.id;
            hiddenInputsContainer.appendChild(inp);
        });

        sourceButtons.forEach((btn) => {
            btn.classList.toggle("active", btn.dataset.source === source);
        });

        catalogList.innerHTML = "";
        const filteredCatalog = places.filter((p) => {
            if (source === "saved" && !p.isSaved) return false;
            if (searchQuery && !p.name.toLowerCase().includes(searchQuery.toLowerCase())) return false;
            return true;
        });

        if (filteredCatalog.length === 0) {
            catalogList.innerHTML = places.length === 0
                ? `<li class="catalog-empty">Brak miejsc w bazie. Miejsca dodaje administrator miasta.</li>`
                : `<li class="catalog-empty">Brak miejsc pasujących do wyszukiwania.</li>`;
        }

        filteredCatalog.forEach((p) => {
            const isAdded = selectedIds.includes(p.id);
            const li = document.createElement("li");
            li.innerHTML = `
                <span class="catalog-place-info">
                    <span class="catalog-place-name">${escapeHtml(p.name)}</span>
                    <span class="catalog-place-meta">${escapeHtml(p.category)} · ${escapeHtml(p.cityName)}${p.isSaved ? " · zapisane" : ""}</span>
                </span>
                <button type="button" class="btn-toggle-place ${isAdded ? "added" : ""}">
                    ${isAdded ? "Dodane ✓" : "+ Dodaj"}
                </button>
            `;
            li.querySelector("button").addEventListener("click", () => togglePlace(p.id));
            catalogList.appendChild(li);
        });

        document.getElementById("empty-stops-msg").style.display = selectedPlaces.length === 0 ? "block" : "none";
        stopsList.innerHTML = "";
        selectedPlaces.forEach((p, i) => {
            const li = document.createElement("li");
            li.innerHTML = `
                <span class="stop-order-badge">${i + 1}</span>
                <span class="stop-order-name">${escapeHtml(p.name)}</span>
                <button type="button" class="btn-stop-ctrl" data-act="up" aria-label="Przesuń wyżej">↑</button>
                <button type="button" class="btn-stop-ctrl" data-act="down" aria-label="Przesuń niżej">↓</button>
                <button type="button" class="btn-stop-ctrl remove" data-act="remove" aria-label="Usuń z trasy">✕</button>
            `;
            li.querySelector('[data-act="up"]').addEventListener("click", () => movePlace(i, -1));
            li.querySelector('[data-act="down"]').addEventListener("click", () => movePlace(i, 1));
            li.querySelector('[data-act="remove"]').addEventListener("click", () => togglePlace(p.id));
            stopsList.appendChild(li);
        });

        document.getElementById("needs-route-hint").style.display =
            (!route && selectedPlaces.length >= 2) ? "block" : "none";

        markersLayer.clearLayers();
        places.forEach((p) => {
            const idx = selectedIds.indexOf(p.id);
            const icon = L.divIcon({
                className: "trip-div-icon",
                iconSize: [0, 0],
                html: `<span class="map-marker-btn ${idx >= 0 ? "active" : "inactive"}">${idx >= 0 ? idx + 1 : ""}</span>`
            });
            L.marker([p.latitude, p.longitude], {icon, title: p.name, zIndexOffset: idx >= 0 ? 1000 : 0})
                .on("click", () => togglePlace(p.id))
                .addTo(markersLayer);
        });

        previewLine.setLatLngs(route ? [] : selectedPlaces.map((p) => [p.latitude, p.longitude]));
        routeShadow.setLatLngs(route ? route.coordinates : []);
        routeLine.setLatLngs(route ? route.coordinates : []);

        const summaryBadges = document.getElementById("routed-summary-badges");
        if (route) {
            summaryBadges.style.display = "flex";
            document.getElementById("routed-km-duration").textContent =
                `${route.distanceKm.toFixed(1).replace(".", ",")} km · ${formatDuration(route.durationMin)}`;
        } else {
            summaryBadges.style.display = "none";
        }
    }

    function escapeHtml(str) {
        return String(str ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;");
    }

    searchInput.addEventListener("input", (e) => {
        searchQuery = e.target.value;
        render();
    });

    sourceButtons.forEach((btn) => {
        btn.addEventListener("click", () => {
            source = btn.dataset.source;
            render();
        });
    });

    routeBtn.addEventListener("click", async () => {
        const stopsErr = document.getElementById("stops-validation-msg");
        if (selectedIds.length < 2) {
            stopsErr.textContent = "Trasa musi mieć co najmniej 2 miejsca.";
            return;
        }
        stopsErr.textContent = "";
        routeErr.textContent = "";

        const requestedOrder = selectedIds.join(",");
        routeBtn.disabled = true;
        routeBtn.textContent = "Wyznaczam…";

        try {
            const res = await fetch(routeBtn.dataset.routeUrl, {
                method: "POST",
                headers: {"Content-Type": "application/json", "RequestVerificationToken": token},
                body: JSON.stringify({placeIds: selectedIds, mode: "foot"})
            });
            if (!res.ok) throw new Error(`HTTP ${res.status}`);

            const result = await res.json();

            if (requestedOrder === selectedIds.join(",")) {
                route = result;
            }
        } catch {
            route = null;
            routeErr.textContent = "Nie udało się wyznaczyć trasy. Spróbuj ponownie za chwilę.";
        } finally {
            routeBtn.disabled = false;
            routeBtn.textContent = "Wyznacz trasę";
            render();
            if (route) {
                map.fitBounds(routeLine.getBounds(), {padding: [40, 40]});
            }
        }
    });

    form.addEventListener("submit", (e) => {
        let valid = true;
        const nameErr = document.getElementById("name-validation-msg");
        const stopsErr = document.getElementById("stops-validation-msg");

        if (!nameInput.value.trim()) {
            nameErr.textContent = "Podaj nazwę trasy.";
            nameInput.classList.add("input-invalid");
            valid = false;
        } else {
            nameErr.textContent = "";
            nameInput.classList.remove("input-invalid");
        }

        if (selectedIds.length < 2) {
            stopsErr.textContent = "Trasa musi mieć co najmniej 2 miejsca.";
            valid = false;
        } else {
            stopsErr.textContent = "";
        }

        if (!valid) {
            e.preventDefault();
        }
    });

    render();
});