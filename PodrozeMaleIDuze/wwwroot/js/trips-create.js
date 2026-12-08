document.addEventListener("DOMContentLoaded", () => {
    const places = window.__CREATE_PLACES__ || [];
    let selectedIds = [...(window.__INITIAL_SELECTED__ || [])];
    let source = "all";
    let searchQuery = "";
    let routed = false;

    const catalogList = document.getElementById("places-catalog-list");
    const stopsList = document.getElementById("selected-stops-list");
    const markersLayer = document.getElementById("map-markers-layer");
    const hiddenInputsContainer = document.getElementById("hidden-selected-inputs");
    const searchInput = document.getElementById("place-search-input");
    const sourceButtons = document.querySelectorAll(".source-btn");
    const routeBtn = document.getElementById("btn-compute-route");
    const form = document.getElementById("create-trip-form");
    const nameInput = document.getElementById("input-trip-name");

    function byId(id) {
        return places.find((p) => p.id === id);
    }

    function togglePlace(id) {
        if (selectedIds.includes(id)) {
            selectedIds = selectedIds.filter((x) => x !== id);
        } else {
            selectedIds.push(id);
        }
        routed = false;
        render();
    }

    function movePlace(index, delta) {
        const target = index + delta;
        if (target < 0 || target >= selectedIds.length) return;
        const copy = [...selectedIds];
        [copy[index], copy[target]] = [copy[target], copy[index]];
        selectedIds = copy;
        routed = false;
        render();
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
                    <span class="catalog-place-meta">${escapeHtml(p.category)}${p.isSaved ? " · zapisane" : ""}</span>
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

        document.getElementById("needs-route-hint").style.display = (!routed && selectedPlaces.length >= 2) ? "block" : "none";

        const path = [];
        selectedPlaces.forEach((p, i) => {
            if (i === 0) {
                path.push([p.mapX, p.mapY]);
                return;
            }
            const prev = selectedPlaces[i - 1];
            path.push([p.mapX, prev.mapY], [p.mapX, p.mapY]);
        });

        let px = 0;
        for (let i = 1; i < path.length; i++) {
            px += Math.abs(path[i][0] - path[i - 1][0]) + Math.abs(path[i][1] - path[i - 1][1]);
        }

        const kmNum = (px * 4.2) / 1000;
        const mins = Math.max(1, Math.round((kmNum / 5) * 60));

        const isRoutedValid = routed && selectedPlaces.length >= 2;

        const previewLine = document.getElementById("preview-polyline");
        previewLine.setAttribute("points", selectedPlaces.map((p) => `${p.mapX},${p.mapY}`).join(" "));
        previewLine.setAttribute("opacity", isRoutedValid ? "0" : "0.8");

        const routePointsStr = path.map((q) => q.join(",")).join(" ");
        const shadowLine = document.getElementById("route-shadow-polyline");
        const mainLine = document.getElementById("route-main-polyline");
        shadowLine.setAttribute("points", routePointsStr);
        mainLine.setAttribute("points", routePointsStr);
        shadowLine.setAttribute("opacity", isRoutedValid ? "0.12" : "0");
        mainLine.setAttribute("opacity", isRoutedValid ? "1" : "0");

        const summaryBadges = document.getElementById("routed-summary-badges");
        if (isRoutedValid) {
            summaryBadges.style.display = "flex";
            const durationStr = mins >= 60 ? `${Math.floor(mins / 60)} h ${mins % 60} min` : `${mins} min`;
            document.getElementById("routed-km-duration").textContent = `${kmNum.toFixed(1).replace(".", ",")} km · ${durationStr}`;
        } else {
            summaryBadges.style.display = "none";
        }

        markersLayer.innerHTML = "";
        places.forEach((p) => {
            const idx = selectedIds.indexOf(p.id);
            const btn = document.createElement("button");
            btn.type = "button";
            btn.className = "map-marker-btn " + (idx >= 0 ? "active" : "inactive");
            btn.style.left = `${(p.mapX / 6)}%`;
            btn.style.top = `${(p.mapY / 4.2)}%`;
            btn.title = p.name;
            btn.setAttribute("aria-label", (idx >= 0 ? "Usuń z trasy: " : "Dodaj do trasy: ") + p.name);
            btn.textContent = idx >= 0 ? String(idx + 1) : "";
            btn.addEventListener("click", () => togglePlace(p.id));
            markersLayer.appendChild(btn);
        });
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

    routeBtn.addEventListener("click", () => {
        const stopsErr = document.getElementById("stops-validation-msg");
        if (selectedIds.length >= 2) {
            routed = true;
            stopsErr.textContent = "";
        } else {
            stopsErr.textContent = "Trasa musi mieć co najmniej 2 miejsca.";
        }
        render();
    });

    form.addEventListener("submit", (e) => {
        let valid = true;
        const nameErr = document.getElementById("name-validation-msg");
        const stopsErr = document.getElementById("stops-validation-msg");

        if (!nameInput.value.trim()) {
            nameErr.textContent = "Podaj nazwę trasy (maks. 100 znaków).";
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