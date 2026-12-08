document.addEventListener("DOMContentLoaded", () => {
    const trips = window.__TRIPS_DATA__ || [];
    let activeTab = window.__INITIAL_TAB__ || "todo";
    let selectedId = window.__SELECTED_ID__;
    let mode = "foot";

    const listContainer = document.getElementById("trips-list-container");
    const detailPanel = document.getElementById("trip-detail-panel");
    const tabButtons = document.querySelectorAll(".tab-btn");
    const modeButtons = document.querySelectorAll(".mode-btn");
    const distanceBadge = document.getElementById("detail-distance-duration");
    const routeUrl = detailPanel.dataset.routeUrl;
    const token = document.querySelector('input[name="__RequestVerificationToken"]').value;

    const routeCache = {};
    let requestSeq = 0;

    const fmt = (n) => String(n).replace(".", ",");
    const formatDuration = (mins) => mins >= 60 ? `${Math.floor(mins / 60)} h ${mins % 60} min` : `${mins} min`;

    const map = L.map("detail-map");
    L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 19,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
    }).addTo(map);

    const pinsLayer = L.layerGroup().addTo(map);
    const routeShadow = L.polyline([], {color: "#1C2321", weight: 9, opacity: 0.12}).addTo(map);
    const routeLine = L.polyline([], {color: "#E08A3C", weight: 4}).addTo(map);

    function getFilteredTrips() {
        return trips.filter((t) => (activeTab === "done") === t.isCompleted);
    }

    function render() {
        const inTab = getFilteredTrips();

        tabButtons.forEach((btn) => {
            btn.classList.toggle("active", btn.dataset.tab === activeTab);
        });

        let sel = inTab.find((t) => t.id === selectedId) || inTab[0];
        if (sel) {
            selectedId = sel.id;
        }

        listContainer.innerHTML = "";
        if (inTab.length === 0) {
            listContainer.innerHTML = activeTab === "todo"
                ? `<div class="trips-empty-box">Nie masz jeszcze zaplanowanych tras. Kliknij „Nowa trasa”, żeby dodać pierwszą.</div>`
                : `<div class="trips-empty-box">Nie masz jeszcze zrobionych tras.</div>`;
            detailPanel.style.display = "none";
            return;
        }

        detailPanel.style.display = "flex";
        map.invalidateSize();

        inTab.forEach((t) => {
            const btn = document.createElement("button");
            btn.type = "button";
            btn.className = "trip-list-card" + (t.id === sel.id ? " selected" : "");
            btn.innerHTML = `
                <span class="trip-card-head">
                    <span class="trip-card-name">${escapeHtml(t.name)}</span>
                    <span class="trip-chip ${t.isCompleted ? "done" : "todo"}">
                        ${t.isCompleted ? "Zrobiona" : "Do zrobienia"}
                    </span>
                </span>
                <span class="trip-card-meta">${escapeHtml(t.city)} · ${t.stops.length} miejsca · ${t.km > 0 ? fmt(t.km) + " km" : "dystans nieznany"}</span>
                <span class="trip-card-date">${escapeHtml(t.dateLabel)}</span>
            `;
            btn.addEventListener("click", () => {
                selectedId = t.id;
                render();
            });
            listContainer.appendChild(btn);
        });

        document.getElementById("detail-name").textContent = sel.name;
        document.getElementById("detail-desc").textContent = sel.description;

        modeButtons.forEach((btn) => {
            btn.classList.toggle("active", btn.dataset.mode === mode);
        });

        drawStops(sel);
        renderStopsList(sel, null);
        loadRoute(sel);

        document.getElementById("toggle-trip-id").value = sel.id;
        document.getElementById("toggle-current-tab").value = sel.isCompleted ? "todo" : "done";

        const toggleBtn = document.getElementById("btn-toggle-complete");
        if (sel.isCompleted) {
            toggleBtn.textContent = "Przywróć do planów";
            toggleBtn.className = "btn-action-restore";
        } else {
            toggleBtn.textContent = "Oznacz jako zrobioną";
            toggleBtn.className = "btn-action-dark";
        }
    }

    function drawStops(trip) {
        const latLngs = trip.stops.map((s) => [s.latitude, s.longitude]);

        pinsLayer.clearLayers();
        trip.stops.forEach((s, i) => {
            const icon = L.divIcon({
                className: "trip-div-icon",
                iconSize: [0, 0],
                html: `<span class="map-pin">${i + 1}</span>`
            });
            L.marker([s.latitude, s.longitude], {icon, title: s.name, keyboard: false}).addTo(pinsLayer);
        });

        routeShadow.setLatLngs([]);
        routeLine.setLatLngs(latLngs);
        routeLine.setStyle({dashArray: "4 8", opacity: 0.6});

        map.fitBounds(latLngs, {padding: [40, 40], maxZoom: 16});
    }

    function renderStopsList(trip, route) {
        const stopsList = document.getElementById("detail-stops-list");
        stopsList.innerHTML = "";
        trip.stops.forEach((s, i) => {
            let nextText = "meta";
            if (i < trip.stops.length - 1) {
                nextText = route ? `↓ ${fmt(route.legsKm[i].toFixed(1))} km` : "↓ …";
            }

            const li = document.createElement("li");
            li.innerHTML = `
                <span class="stop-num">${i + 1}</span>
                <span class="stop-info">
                    <span class="stop-name">${escapeHtml(s.name)}</span>
                    <span class="stop-cat">${escapeHtml(s.category)}</span>
                </span>
                <span class="stop-next">${nextText}</span>
            `;
            stopsList.appendChild(li);
        });
    }

    async function loadRoute(trip) {
        const key = `${trip.id}:${mode}`;
        const seq = ++requestSeq;
        distanceBadge.textContent = "Wyznaczam trasę…";

        try {
            if (!routeCache[key]) {
                const res = await fetch(routeUrl, {
                    method: "POST",
                    headers: {"Content-Type": "application/json", "RequestVerificationToken": token},
                    body: JSON.stringify({placeIds: trip.stops.map((s) => s.placeId), mode})
                });
                if (!res.ok) throw new Error(`HTTP ${res.status}`);
                routeCache[key] = await res.json();
            }

            if (seq !== requestSeq) return;
            showRoute(trip, routeCache[key]);
        } catch {
            if (seq !== requestSeq) return;
            distanceBadge.textContent = trip.km > 0
                ? `${fmt(trip.km)} km · nie udało się pobrać trasy`
                : "Nie udało się wyznaczyć trasy";
        }
    }

    function showRoute(trip, route) {
        routeShadow.setLatLngs(route.coordinates);
        routeLine.setLatLngs(route.coordinates);
        routeLine.setStyle({dashArray: mode === "foot" ? "2 8" : null, opacity: 1});
        map.fitBounds(routeLine.getBounds(), {padding: [40, 40]});

        distanceBadge.textContent = `${fmt(route.distanceKm.toFixed(1))} km · ${formatDuration(route.durationMin)}`;
        renderStopsList(trip, route);
    }

    function escapeHtml(str) {
        return String(str ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;");
    }

    tabButtons.forEach((btn) => {
        btn.addEventListener("click", () => {
            activeTab = btn.dataset.tab;
            const first = getFilteredTrips()[0];
            if (first) selectedId = first.id;
            render();
        });
    });

    modeButtons.forEach((btn) => {
        btn.addEventListener("click", () => {
            mode = btn.dataset.mode;
            render();
        });
    });

    render();
});