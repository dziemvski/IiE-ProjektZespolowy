const cfg = document.getElementById('mapConfig').dataset;
const LOGIN_URL = cfg.loginUrl;
const session = cfg.authenticated === 'true' ? {username: cfg.username} : null;
const role = cfg.role || 'Guest';                 // Admin | CityAdmin | User | Guest
const isAdmin = role === 'Admin';
const isCityAdmin = role === 'CityAdmin';
const myCities = isCityAdmin && cfg.city ? [cfg.city] : [];
const myCityId = isCityAdmin && cfg.cityId ? Number(cfg.cityId) : null;
const canEditPlaces = isAdmin || isCityAdmin;
const canSave = role === 'User';                  // zapisane miejsca tylko dla zwykłego użytkownika

const CATS = {
    'Zamki': {color: '#B89C9C', art: 'castle'},
    'Góry': {color: '#7C93A6', art: 'mountains'},
    'Natura': {color: '#8FA88A', art: 'trees'},
    'Woda': {color: '#6FA3A8', art: 'water'},
    'Miasta': {color: '#E0A96D', art: 'city'},
    'Muzea': {color: '#9B8AA8', art: 'museum'},
    'Zabytki': {color: '#C98B6B', art: 'arch'},
};
const REGIONS = ['dolnośląskie', 'kujawsko-pomorskie', 'lubelskie', 'lubuskie', 'łódzkie', 'małopolskie', 'mazowieckie', 'opolskie', 'podkarpackie', 'podlaskie', 'pomorskie', 'śląskie', 'świętokrzyskie', 'warmińsko-mazurskie', 'wielkopolskie', 'zachodniopomorskie'];

let places = [];

const LOCATIONS = {
    'Białystok': [53.1325, 23.1688],
    'Warszawa': [52.2297, 21.0122],
    'Kraków': [50.0647, 19.9450],
    'Gdańsk': [54.3520, 18.6466],
    'Wrocław': [51.1079, 17.0385],
    'Poznań': [52.4064, 16.9252],
    'Łódź': [51.7592, 19.4560],
    'Zakopane': [49.2992, 19.9496],
};

const $ = s => document.querySelector(s);
const norm = s => (s || '').toLowerCase().normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/ł/g, 'l');
const esc = s => String(s).replace(/[&<>"']/g, c => ({
    '&': '&amp;',
    '<': '&lt;',
    '>': '&gt;',
    '"': '&quot;',
    "'": '&#39;'
}[c]));
let favs = new Set();

/* odległość w km (wzór haversine) */
function distKm(a, b) {
    const R = 6371, r = Math.PI / 180, dLat = (b[0] - a[0]) * r, dLon = (b[1] - a[1]) * r;
    const h = Math.sin(dLat / 2) ** 2 + Math.cos(a[0] * r) * Math.cos(b[0] * r) * Math.sin(dLon / 2) ** 2;
    return 2 * R * Math.asin(Math.sqrt(h));
}

/* punkt w wielokącie (granice miast i województw) */
function inRing(pt, ring) {
    let c = false;
    for (let i = 0, j = ring.length - 1; i < ring.length; j = i++) {
        const [xi, yi] = ring[i], [xj, yj] = ring[j];
        if ((yi > pt[1]) !== (yj > pt[1]) && pt[0] < (xj - xi) * (pt[1] - yi) / (yj - yi) + xi) c = !c;
    }
    return c;
}

function inFeature(pt, f) {
    const polys = f.geometry.type === 'Polygon' ? [f.geometry.coordinates] : f.geometry.coordinates;
    return polys.some(p => inRing(pt, p[0]) && !p.slice(1).some(h => inRing(pt, h)));
}

const cityAt = (lon, lat) => GEO.cities.features.find(f => inFeature([lon, lat], f))?.properties.name || null;
const regionAt = (lon, lat) => GEO.woj.features.find(f => inFeature([lon, lat], f))?.properties.name || null;

function toast(html) {
    const t = $('#toast');
    t.innerHTML = html;
    t.classList.add('show');
    clearTimeout(toast.t);
    toast.t = setTimeout(() => t.classList.remove('show'), 2600);
}

const ART = {
    castle: '<path d="M10 110H190M30 110V50h20v60M30 50v-8h5v6h5v-6h5v6h5v-8M150 110V50h20v60M150 50v-8h5v6h5v-6h5v6h5v-8M50 110V70h100v40M88 70V30h24v40M88 30l12-18 12 18M92 110V92a8 8 0 0 1 16 0v18"/>',
    mountains: '<path d="M5 100 55 30l25 28 32-44 38 48 20-18 25 56M30 106c30-8 110-8 140 0"/>',
    trees: '<path d="M10 110h180M45 110V80M45 20 25 55h10L18 80h54L55 55h10ZM100 110V86M100 34 84 62h8L78 86h44l-14-24h8ZM152 110V78M152 14l-22 36h11l-19 28h60l-19-28h11Z"/>',
    water: '<path d="M10 96c20-8 30 8 50 0s30 8 50 0 30 8 50 0 20 8 30 0M10 110c20-8 30 8 50 0s30 8 50 0 30 8 50 0 20 8 30 0M100 86V20l40 56H100M100 30 72 76h28"/>',
    city: '<path d="M10 110h180M24 110V60h30v50M54 110V40l20-16 20 16v70M94 110V70h28v40M122 110V50h20l10-14 10 14h12v60M34 72h10M34 88h10M66 56h16M66 74h16M66 92h16M132 66h12M132 84h12"/>',
    museum: '<path d="M20 110h160M30 100h140M36 50h128L100 18ZM48 58v40M76 58v40M104 58v40M132 58v40M152 58v40"/>',
    arch: '<path d="M10 110h180M40 110V50a60 60 0 0 1 120 0v60M64 110V58a36 36 0 0 1 72 0v52M100 8v14M93 15h14"/>',
};
const photoCache = new Map();

function photo(p, i, w = 800, h = 520) {
    if (p.images?.length) return p.images[i % p.images.length].url;
    const key = p.id + '-' + i + '-' + w;
    if (photoCache.has(key)) return photoCache.get(key);
    const c = CATS[p.category]?.color || '#B89C9C';
    const tints = [['#FFFFFF', .55], ['#F7F5F0', .35], ['#FFFFFF', .15], ['#1C2321', .08], ['#F8B97A', .3], ['#FFFFFF', .7]];
    const [tc, ta] = tints[i % tints.length];
    const sc = [1.6, 2.2, 1.3, 2.6, 1.9, 1.5][i % 6], ox = [0, -60, 40, -120, -30, 60][i % 6];
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">
    <defs><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="${c}"/><stop offset="1" stop-color="${c}" stop-opacity=".7"/></linearGradient></defs>
    <rect width="100%" height="100%" fill="url(#g)"/><rect width="100%" height="100%" fill="${tc}" opacity="${ta}"/>
    <g transform="translate(${w / 2 - 100 * sc + ox} ${h - 125 * sc}) scale(${sc})" fill="none" stroke="#fff" stroke-opacity=".85" stroke-width="${1.6 / sc * 1.4}" stroke-linecap="round" stroke-linejoin="round">${ART[CATS[p.category]?.art || 'arch']}</g>
    <text x="24" y="${h - 22}" font-family="sans-serif" font-size="14" fill="#fff" fill-opacity=".8">zdjęcie ${i + 1}/6 · ${esc(p.name)}</text></svg>`;
    const url = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(svg);
    photoCache.set(key, url);
    return url;
}

const gmaps = p => `https://www.google.com/maps/search/?api=1&query=${p.lat},${p.lon}`;

const C = {sea: '#E4ECEB', peach: '#F8B97A', rose: '#B89C9C'};
const PL_BOUNDS = [[49.0, 14.07], [54.84, 24.15]];            // [[lat, lon], [lat, lon]]
const ZOOM_NAMES = [[0, 'Cała Polska'], [7, 'Województwa i miasta'], [9, 'Lasy i drogi'], [12.5, 'Ulice i wsie'], [14, 'Budynki']];

const clamp01 = t => Math.min(1, Math.max(0, t));
const lerp = (z, z0, z1, v0, v1) => v0 + (v1 - v0) * clamp01((z - z0) / (z1 - z0));
// progi poniżej liczone są "po makietowemu": zoom Leaflet minus 1
const mz = () => map.getZoom() - 1;

const map = L.map('map', {
    zoomControl: false,                 // własne przyciski .zoom w widoku
    zoomSnap: 0.25,
    minZoom: 5.5,
    maxZoom: 18,
    maxBounds: [[44, 2], [60, 36]],
    maxBoundsViscosity: 1
});
map.attributionControl.addAttribution('Dane: Natural Earth, polska-geojson');

map.createPane('basePane').style.zIndex = 150;                 // pod kafelkami
map.createPane('labelPane').style.zIndex = 450;                // nad liniami, pod pinezkami
map.getPane('labelPane').style.pointerEvents = 'none';

const geo = (data, opts) => L.geoJSON(data, {interactive: false, ...opts}).addTo(map);
const onlyPoland = f => f.properties.pl === 1;

geo(GEO.land, {
    pane: 'basePane',
    style: f => ({stroke: false, fillColor: f.properties.pl === 1 ? '#FFFDF9' : '#EEEBE4', fillOpacity: 1})
});

const tiles = L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    minZoom: 9, maxZoom: 19, opacity: 0,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
}).addTo(map);

const grat = geo(GEO.grat, {style: {color: C.peach, weight: 0.7, opacity: 0.45}});
const mask = geo(GEO.mask, {style: {stroke: false, fillColor: '#F2EFE9', fillOpacity: 0.55}});
const cities = geo(GEO.cities, {
    style: {
        color: C.rose,
        weight: 0.6,
        dashArray: '4 3',
        opacity: 0,
        fillColor: C.peach,
        fillOpacity: 0
    }
});
const woj = geo(GEO.woj, {style: {color: C.peach, weight: 0.8, opacity: 0.85, fill: false}});
geo(GEO.land, {filter: onlyPoland, style: {color: C.peach, weight: 8, opacity: 0.25, fill: false, lineJoin: 'round'}});
const plLine = geo(GEO.land, {
    filter: onlyPoland,
    style: {color: C.peach, weight: 1.8, opacity: 1, fill: false, lineJoin: 'round'}
});

GEO.wojLabels.features.forEach(f => {
    L.marker([f.geometry.coordinates[1], f.geometry.coordinates[0]], {
        pane: 'labelPane', interactive: false, keyboard: false,
        icon: L.divIcon({className: 'woj-label', html: '<span>' + esc(f.properties.name) + '</span>', iconSize: [0, 0]})
    }).addTo(map);
});

/* przezroczystość i grubość warstw zależą od przybliżenia */
function updateLayers() {
    const z = mz();
    grat.setStyle({opacity: lerp(z, 5, 7.5, 0.45, 0)});
    mask.setStyle({fillOpacity: lerp(z, 5, 10, 0.55, 0.35)});
    cities.setStyle({
        opacity: lerp(z, 6.5, 8, 0, 0.9),
        weight: lerp(z, 7, 12, 0.6, 1.6),
        fillOpacity: z < 8.5 ? lerp(z, 7, 8.5, 0, 0.1) : lerp(z, 8.5, 12, 0.1, 0.04)
    });
    woj.setStyle({weight: lerp(z, 5, 10, 0.8, 2)});
    plLine.setStyle({weight: lerp(z, 5, 10, 1.8, 3)});
    map.getPane('labelPane').style.opacity = lerp(z, 7.5, 8.5, 1, 0);
    tiles.setOpacity(lerp(z, 8, 10, 0, 0.85));
    $('#zoomLevel').textContent = ZOOM_NAMES.filter(([m]) => z >= m).pop()[1];
}

map.on('zoomend', updateLayers);
map.fitBounds(PL_BOUNDS, {paddingTopLeft: [40, 80], paddingBottomRight: [40, 70], animate: false});
updateLayers();

/*  lokalizacja użytkownika i promień  */
let userLoc = {name: 'Białystok', lat: LOCATIONS['Białystok'][0], lon: LOCATIONS['Białystok'][1]};
let radiusKm = 50;
const inRadius = p => distKm([userLoc.lat, userLoc.lon], [p.lat, p.lon]) <= radiusKm;
const kmTo = p => Math.round(distKm([userLoc.lat, userLoc.lon], [p.lat, p.lon]));

const radiusCircle = L.circle([userLoc.lat, userLoc.lon], {
    radius: radiusKm * 1000, interactive: false,
    color: '#4A7BD0', weight: 1.5, opacity: 0.7, dashArray: '3 2', fillColor: '#4A7BD0', fillOpacity: 0.05
}).addTo(map);
const meMarker = L.marker([userLoc.lat, userLoc.lon], {
    title: 'Twoja lokalizacja', interactive: false, keyboard: false,
    icon: L.divIcon({className: 'me', iconSize: [18, 18]})
}).addTo(map);

function fitArea(duration = 900) {
    map.fitBounds(radiusCircle.getBounds(), {
        paddingTopLeft: [40, 70], paddingBottomRight: [40, 60], animate: duration > 0, duration: duration / 1000
    });
}

function updateArea(fly = true) {
    radiusCircle.setLatLng([userLoc.lat, userLoc.lon]).setRadius(radiusKm * 1000);
    meMarker.setLatLng([userLoc.lat, userLoc.lon]);
    $('#locName').textContent = userLoc.name;
    $('#radiusSeg').querySelectorAll('button').forEach(b => b.classList.toggle('on', +b.dataset.r === radiusKm));
    if (fly) fitArea();
    applyFilter(false);
    renderPopular();
}

$('#locSel').innerHTML = Object.keys(LOCATIONS).map(n => `<option>${n}</option>`).join('');
$('#locSel').onchange = e => {
    const n = e.target.value;
    userLoc = {name: n, lat: LOCATIONS[n][0], lon: LOCATIONS[n][1]};
    closeSheet();
    updateArea();
};
$('#radiusSeg').addEventListener('click', e => {
    const b = e.target.closest('button');
    if (!b) return;
    radiusKm = +b.dataset.r;
    updateArea();
});
$('#geoBtn').onclick = () => {
    if (!navigator.geolocation) return toast('Przeglądarka nie udostępnia lokalizacji');
    toast('Pobieram lokalizację…');
    navigator.geolocation.getCurrentPosition(pos => {
        const {latitude: lat, longitude: lon} = pos.coords;
        userLoc = {name: cityAt(lon, lat) || 'Twoja lokalizacja', lat, lon};
        updateArea();
        toast('Ustawiono Twoją lokalizację');
    }, () => toast('Nie udało się pobrać lokalizacji — wybierz miasto z listy'), {timeout: 8000});
};
const PIN = 'M12 0C5.4 0 0 5.3 0 11.9 0 20.6 12 34 12 34s12-13.4 12-22.1C24 5.3 18.6 0 12 0Z';
const markers = new Map();
let activeId = null, firstDrop = true;

function pinIcon(color, extraClass = '') {
    return L.divIcon({
        className: ('pin ' + extraClass).trim(), iconSize: [24, 34], iconAnchor: [12, 34],
        html: `<svg viewBox="0 0 24 34"><path class="shape" d="${PIN}" fill="${color ?? '#B89C9C'}"/><circle cx="12" cy="11.5" r="4.4" fill="#fff"/></svg>`
    });
}

function renderPins() {
    for (const [id, m] of markers) if (!places.some(p => p.id === id)) {
        m.remove();
        markers.delete(id);
    }
    places.slice().sort((a, b) => b.lat - a.lat).forEach((p, i) => {
        let m = markers.get(p.id);
        if (!m) {
            m = L.marker([p.lat, p.lon], {
                icon: pinIcon(CATS[p.category]?.color, firstDrop ? 'drop' : ''),
                title: p.name,
                keyboard: false
            }).addTo(map);
            if (firstDrop) m.getElement().querySelector('svg').style.animationDelay = (0.5 + i * 0.04) + 's';
            m.on('click', () => {
                if (!picking) select(p.id);
            });
            markers.set(p.id, m);
        } else {
            m.setLatLng([p.lat, p.lon]);
            m.getElement().querySelector('.shape').setAttribute('fill', CATS[p.category]?.color ?? '#B89C9C');
            m.getElement().title = p.name;
        }
    });
    firstDrop = false;
    applyFilter(false);
    markActive();
}

function markActive() {
    for (const [id, m] of markers) {
        const el = m.getElement(), p = places.find(x => x.id === id);
        el.classList.toggle('active', id === activeId);
        el.classList.toggle('out', !(p && inRadius(p)) && id !== activeId);
    }
}

function flyTo(p) {
    const sheetH = $('#sheet').offsetHeight;
    const zoom = Math.max(map.getZoom(), 11.5);
    // środek mapy przesuwamy w dół, żeby pinezka była nad kartą miejsca
    const target = map.project([p.lat, p.lon], zoom).add([0, sheetH / 2]);
    map.flyTo(map.unproject(target, zoom), zoom, {duration: 1.1});
}

$('#zIn').onclick = () => map.zoomIn();
$('#zOut').onclick = () => map.zoomOut();
$('#zReset').onclick = () => {
    closeSheet();
    fitArea();
};

/* =====================================================================
   KARTA MIEJSCA
   ===================================================================== */
const ICON = {
    heart: '<svg viewBox="0 0 24 24" fill="none" stroke-width="1.7" stroke-linejoin="round"><path d="M12 20s-7-4.4-7-10a4 4 0 0 1 7-2.6A4 4 0 0 1 19 10c0 5.6-7 10-7 10Z"/></svg>',
    grid: '<svg viewBox="0 0 24 24" fill="none" stroke-width="1.6"><rect x="4" y="4" width="7" height="7" rx="1.5"/><rect x="13" y="4" width="7" height="7" rx="1.5"/><rect x="4" y="13" width="7" height="7" rx="1.5"/><rect x="13" y="13" width="7" height="7" rx="1.5"/></svg>',
    ext: '<svg viewBox="0 0 24 24" fill="none" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"><path d="M14 4h6v6M20 4l-9 9M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5"/></svg>',
    edit: '<svg viewBox="0 0 24 24" fill="none" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"><path d="M4 20h4L19 9l-4-4L4 16v4ZM13.5 6.5l4 4"/></svg>',
    trash: '<svg viewBox="0 0 24 24" fill="none" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round"><path d="M5 7h14M10 7V5h4v2M7 7l1 13h8l1-13"/></svg>',
    user: '<svg viewBox="0 0 24 24" fill="none" stroke-width="1.6" stroke-linecap="round"><circle cx="12" cy="8" r="4"/><path d="M4 21c1.5-4 4.5-6 8-6s6.5 2 8 6"/></svg>',
};
const canManage = p => isAdmin || (isCityAdmin && p.cityId === myCityId);

async function loadDetails(p) {
    if (p.detailsLoaded) return;

    try {
        const res = await fetch(`/api/places/${p.id}`);

        if (!res.ok) {
            throw new Error(`GET /api/places/${p.id}: ${res.status}`);
        }

        const details = await res.json();
        p.desc = details.desc ?? '';
        p.images = details.images;
        p.detailsLoaded = true;
    } catch (e) {
        console.error(e);
    }
}

async function select(id) {
    const p = places.find(x => x.id === id);
    if (!p) return;
    activeId = id;
    markActive();

    await loadDetails(p);
    if (activeId !== id) return;
    const sheet = $('#sheet');
    const fill = () => {
        const photoTotal = p.images?.length || 6;
        const shownPhotos = Math.min(3, photoTotal);
        $('#sheetPhotos').innerHTML = Array.from({length: shownPhotos}, (_, i) =>
            `<button data-i="${i}" aria-label="Zdjęcie ${i + 1}"><img src="${photo(p, i, i ? 400 : 800, i ? 300 : 560)}" alt="${esc(p.name)} — zdjęcie ${i + 1}">${i === 2 && photoTotal > 3 ? `<span class="more">+${photoTotal - 3}</span>` : ''}</button>`).join('');
        const c = CATS[p.category]?.color;
        $('#sheetInfo').innerHTML = `
      <div class="top"><span class="tag"><i style="background:${c}"></i>${esc(p.category)}</span><span>${p.lat.toFixed(4)}, ${p.lon.toFixed(4)}</span></div>
      <h2>${esc(p.name)}</h2>
      <p class="where">${esc(p.city)} · ${esc(p.region)} · ${kmTo(p)} km od: ${esc(userLoc.name)}</p>
      <p class="desc">${esc(p.desc || (p.detailsLoaded ? 'Brak opisu.' : 'Nie udało się wczytać opisu.'))}</p>
      <div class="actions">
        <button class="btn dark" id="aGallery">${ICON.grid}Pełna galeria</button>
        <a class="btn" href="${gmaps(p)}" target="_blank" rel="noopener">${ICON.ext}Google Maps</a>
        ${!session || canSave ? `<button class="btn fav ${favs.has(p.id) ? 'on' : ''}" id="aFav">${ICON.heart}${favs.has(p.id) ? 'Zapisano' : 'Zapisz miejsce'}</button>` : ''}
        ${canManage(p) ? `<button class="btn" id="aEdit">${ICON.edit}Edytuj</button><button class="btn danger" id="aDel">${ICON.trash}Usuń</button>` : ''}
      </div>`;
        $('#sheetPhotos').querySelectorAll('button').forEach(b => b.onclick = () => openGallery(p, +b.dataset.i));
        $('#aGallery').onclick = () => openGallery(p, 0);
        if ($('#aFav')) $('#aFav').onclick = () => toggleFav(p.id);
        if ($('#aEdit')) {
            $('#aEdit').onclick = () => openForm(p);
            armDelete($('#aDel'), p, 'Potwierdź usunięcie');
        }
    };
    if (sheet.classList.contains('open')) {
        sheet.classList.remove('open');
        setTimeout(() => {
            fill();
            sheet.classList.add('open');
        }, 180);
    } else {
        fill();
        requestAnimationFrame(() => sheet.classList.add('open'));
    }
    sheet.setAttribute('aria-hidden', 'false');
    flyTo(p);
    history.replaceState(null, '', '?miejsce=' + p.id);
}

function closeSheet() {
    $('#sheet').classList.remove('open');
    $('#sheet').setAttribute('aria-hidden', 'true');
    activeId = null;
    markActive();
    history.replaceState(null, '', location.pathname);
}

$('#sheetClose').onclick = closeSheet;
map.on('click', e => {
    if (picking) return pickAt(e.latlng);
    closeSheet();
});

async function toggleFav(id) {
    if (!session) return toast('Zaloguj się, żeby zapisywać miejsca · <a href="' + LOGIN_URL + '">Zaloguj</a>');
    const wasSaved = favs.has(id);
    try {
        await api(wasSaved ? 'DELETE' : 'POST', `/api/saved/${id}`);
    } catch (ex) {
        return toast(esc(ex.message));
    }
    wasSaved ? favs.delete(id) : favs.add(id);
    renderFavs();
    const b = $('#aFav');
    if (b && activeId === id) {
        b.classList.toggle('on', !wasSaved);
        b.innerHTML = ICON.heart + (!wasSaved ? 'Zapisano' : 'Zapisz miejsce');
    }
    toast(wasSaved ? 'Usunięto z zapisanych' : 'Dodano do zapisanych');
}

let gPlace, gIdx = 0;

function openGallery(p, i) {
    gPlace = p;
    $('#gTitle').textContent = p.name;
    $('#gThumbs').innerHTML = Array.from({length: p.images?.length || 6}, (_, n) => `<button data-n="${n}"><img src="${photo(p, n, 160, 110)}" alt=""></button>`).join('');
    $('#gThumbs').querySelectorAll('button').forEach(b => b.onclick = () => showG(+b.dataset.n));
    $('#gallery').classList.add('open');
    $('#gallery').setAttribute('aria-hidden', 'false');
    showG(i);
}

function showG(i) {
    const count = gPlace.images?.length || 6;
    gIdx = (i + count) % count;
    const img = $('#gImg');
    img.classList.remove('in');
    setTimeout(() => {
        img.src = photo(gPlace, gIdx, 1200, 800);
        img.alt = `${gPlace.name} — zdjęcie ${gIdx + 1}`;
        requestAnimationFrame(() => img.classList.add('in'));
    }, 120);
    $('#gCount').textContent = `${gIdx + 1} / ${count}`;
    $('#gThumbs').querySelectorAll('button').forEach((b, n) => b.classList.toggle('on', n === gIdx));
}

const closeGallery = () => {
    $('#gallery').classList.remove('open');
    $('#gallery').setAttribute('aria-hidden', 'true');
};
$('#gClose').onclick = closeGallery;
$('#gPrev').onclick = () => showG(gIdx - 1);
$('#gNext').onclick = () => showG(gIdx + 1);
document.addEventListener('keydown', e => {
    if ($('#gallery').classList.contains('open')) {
        if (e.key === 'Escape') closeGallery();
        if (e.key === 'ArrowLeft') showG(gIdx - 1);
        if (e.key === 'ArrowRight') showG(gIdx + 1);
        return;
    }
    if (e.key === 'Escape') {
        if (picking) stopPick(); else closeSheet();
    }
});

let activeCat = null;
const chipsEl = $('#chips');
chipsEl.innerHTML = `<button class="chip on" data-cat="">Wszystkie</button>` +
    Object.entries(CATS).map(([n, c]) => `<button class="chip" data-cat="${n}"><i style="background:${c.color}"></i>${n}</button>`).join('');
chipsEl.addEventListener('click', e => {
    const b = e.target.closest('.chip');
    if (!b) return;
    activeCat = b.dataset.cat || null;
    chipsEl.querySelectorAll('.chip').forEach(c => c.classList.toggle('on', c === b));
    applyFilter(true);
});
$('#legend').innerHTML = Object.entries(CATS).map(([n, c]) => `<span><i style="background:${c.color}"></i>${n}</span>`).join('');

const qEl = $('#q');
qEl.addEventListener('input', () => {
    $('#qClear').classList.toggle('show', !!qEl.value);
    applyFilter(true);
});
$('#qClear').onclick = () => {
    qEl.value = '';
    $('#qClear').classList.remove('show');
    applyFilter(true);
    qEl.focus();
};

function matches(p) {
    if (activeCat && p.category !== activeCat) return false;
    const q = norm(qEl.value).trim();
    if (!q) return true;
    const hay = norm([p.name, p.city, p.region, p.category, p.tags].join(' '));
    return q.split(/\s+/).every(t => hay.includes(t) || (t.length > 4 && hay.includes(t.slice(0, -1))));
}

function plMiejsc(n) {
    const d = n % 10, t = n % 100;
    return n === 1 ? 'miejsce' : (d >= 2 && d <= 4 && (t < 12 || t > 14)) ? 'miejsca' : 'miejsc';
}

function applyFilter(animate) {
    const filtering = !!(activeCat || qEl.value.trim());
    const near = places.filter(inRadius);
    const hits = near.filter(matches);
    for (const [id, m] of markers) {
        const el = m.getElement(), hit = hits.some(p => p.id === id);
        const p = places.find(x => x.id === id);
        el.classList.toggle('out', !(p && inRadius(p)) && id !== activeId);   // poza promieniem — nie pokazujemy
        el.classList.toggle('dim', filtering && !hit);
        el.classList.toggle('match', !!(animate && filtering && hit));
    }
    if (animate) setTimeout(() => markers.forEach(m => m.getElement().classList.remove('match')), 520);

    $('#count').textContent = filtering ? `Znaleziono ${hits.length} z ${near.length} miejsc w promieniu ${radiusKm} km` : `${near.length} ${plMiejsc(near.length)} w promieniu ${radiusKm} km`;
    $('#results').classList.toggle('show', filtering);
    $('#resultList').innerHTML = hits.length
        ? hits.sort((a, b) => kmTo(a) - kmTo(b)).map(p => `<li class="row" data-id="${p.id}"><i style="background:${CATS[p.category]?.color ?? '#B89C9C'}"></i><span class="grow"><b>${esc(p.name)}</b><small>${esc(p.city)} · ${esc(p.category)} · ${kmTo(p)} km</small></span></li>`).join('')
        : `<li class="empty">Nic nie znaleziono w promieniu ${radiusKm} km.${radiusKm < 50 ? ' Spróbuj 50 km.' : ''}</li>`;
    $('#resultList').querySelectorAll('.row').forEach(r => r.onclick = () => select(+r.dataset.id));
}

const mini = p => `<button class="mini" data-id="${p.id}"><img src="${photo(p, 0, 300, 172)}" alt=""><div><b>${esc(p.name)}</b><small>${esc(p.city)}</small></div></button>`;

function bindMini(el) {
    el.querySelectorAll('.mini').forEach(m => m.onclick = () => select(+m.dataset.id));
}

function renderPopular() {
    const el = $('#popular'), list = places.filter(inRadius).sort((a, b) => b.pop - a.pop).slice(0, 6);
    el.innerHTML = list.length ? list.map(mini).join('') : `<p class="empty">Brak miejsc w promieniu ${radiusKm} km.</p>`;
    bindMini(el);
}

function renderFavs() {
    const el = $('#favs');
    if (!session) {
        $('#favCount').textContent = '';
        el.innerHTML = `<p class="empty"><a href="${LOGIN_URL}">Zaloguj się</a>, żeby zapisywać miejsca.</p>`;
        return;
    }
    if (!canSave) {
        $('#favCount').textContent = '';
        el.innerHTML = '<p class="empty">Zapisywanie miejsc jest dostępne dla kont użytkowników.</p>';
        return;
    }
    const list = places.filter(p => favs.has(p.id));
    $('#favCount').textContent = list.length ? list.length + ' ' + plMiejsc(list.length) : '';
    el.innerHTML = list.length ? list.map(mini).join('') : `<p class="empty">Kliknij „Zapisz miejsce” przy miejscu, a pojawi się tutaj.</p>`;
    bindMini(el);
}

function renderWho() {
    document.body.classList.toggle('is-admin', canEditPlaces);
    $('#scopeNote').textContent = isAdmin ? 'wszystkie miejsca' : 'miasto: ' + (myCities.join(', ') || '—');
}

let editingId = null, picking = false, ghost = null;
$('#fRegion').innerHTML = REGIONS.map(r => `<option>${r}</option>`).join('');

let categoryOptions = [], cityOptions = [];

function renderFormOptions() {
    $('#fCat').innerHTML = categoryOptions
        .map(c => `<option value="${c.id}">${esc(c.name)}</option>`).join('');

    const cities = isAdmin ? cityOptions : cityOptions.filter(c => c.id === myCityId);
    $('#fCity').innerHTML = cities
        .map(c => `<option value="${c.id}">${esc(c.name)}</option>`).join('');

    syncRegion();
}

function syncRegion() {
    const city = cityOptions.find(c => c.id === Number($('#fCity').value));
    $('#fRegion').value = city?.region ?? '';
}

$('#fCity').onchange = syncRegion;

async function api(method, url, body) {
    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value ?? '';

    const res = await fetch(url, {
        method,
        headers: {'Content-Type': 'application/json', 'RequestVerificationToken': token},
        body: body ? JSON.stringify(body) : undefined
    });

    if (res.ok) {
        return res.status === 204 ? null : res.json();
    }

    throw new Error(await apiErrorMessage(res));
}

async function apiErrorMessage(res) {
    try {
        const data = await res.json();
        if (data.error) return data.error;
        if (data.errors) return Object.values(data.errors).flat().join(' ');
    } catch {
    }

    if (res.status === 401) return 'Sesja wygasła — zaloguj się ponownie.';
    if (res.status === 403) return 'Nie masz uprawnień do tej operacji.';
    return `Błąd serwera (${res.status}). Spróbuj ponownie.`;
}

function renderManage() {
    if (!canEditPlaces) return;
    const list = places.filter(canManage).sort((a, b) => a.name.localeCompare(b.name, 'pl'));
    if (isCityAdmin && !myCities.length) {
        $('#addBtn').style.display = 'none';
        $('#manageList').innerHTML = '<li class="empty">Nie masz przypisanego miasta. Poproś administratora w panelu admina.</li>';
        return;
    }
    $('#manageList').innerHTML = list.length ? '' : '<li class="empty">Brak miejsc w Twoim mieście — dodaj pierwsze.</li>';
    if (list.length) $('#manageList').innerHTML = list.map(p => `
    <li class="row" data-id="${p.id}"><i style="background:${CATS[p.category]?.color ?? '#B89C9C'}"></i>
      <span class="grow"><b>${esc(p.name)}</b><small>${esc(p.city)} · ${esc(p.region)}</small></span>
      <span class="tools"><button class="tool ed" title="Edytuj">${ICON.edit}</button><button class="tool del" title="Usuń">${ICON.trash}</button></span></li>`).join('');
    $('#manageList').querySelectorAll('.row').forEach(r => {
        const p = places.find(x => x.id === +r.dataset.id);
        r.querySelector('.grow').onclick = () => select(p.id);
        r.querySelector('.ed').onclick = () => openForm(p);
        armDelete(r.querySelector('.del'), p);
    });
}

function armDelete(btn, p, confirmText) {
    const orig = btn.innerHTML;
    btn.onclick = async () => {
        if (!btn.classList.contains('confirm')) {
            btn.classList.add('confirm');
            if (confirmText) btn.innerHTML = ICON.trash + confirmText;
            btn.title = 'Kliknij ponownie, aby usunąć';
            clearTimeout(btn._t);
            btn._t = setTimeout(() => {
                btn.classList.remove('confirm');
                btn.innerHTML = orig;
                btn.title = 'Usuń';
            }, 2600);
            return;
        }

        clearTimeout(btn._t);
        btn.disabled = true;

        try {
            await api('DELETE', `/api/places/${p.id}`);
        } catch (ex) {
            btn.disabled = false;
            btn.classList.remove('confirm');
            btn.innerHTML = orig;
            btn.title = 'Usuń';
            toast(esc(ex.message));
            return;
        }

        places = places.filter(x => x.id !== p.id);
        favs.delete(p.id);
        if (activeId === p.id) closeSheet();
        refreshAll();
        toast(`Usunięto: ${esc(p.name)}`);
    };
}

async function openForm(p) {
    const f = $('#placeForm');

    if (p) {
        await loadDetails(p);
        if (!p.detailsLoaded) {
            toast('Nie udało się wczytać danych miejsca. Spróbuj ponownie.');
            return;
        }
    }

    editingId = p ? p.id : null;
    f.reset();
    $('#formErr').textContent = '';
    $('#imageErr').textContent = '';
    $('#imageManager').hidden = !p;
    renderPlaceImages(p);
    if (p) {
        f.name.value = p.name;
        f.category.value = p.categoryId;
        f.city.value = p.cityId;
        f.desc.value = p.desc;
        f.lat.value = p.lat;
        f.lon.value = p.lon;
    }
    syncRegion();
    f.region.disabled = true;
    $('#saveBtn').textContent = p ? 'Zapisz zmiany' : 'Dodaj';
    $('#formWrap').classList.add('open');
    $('#addBtn').style.display = 'none';
    setGhost(p ? [p.lon, p.lat] : null);
    $('#formWrap').scrollIntoView({behavior: 'smooth', block: 'nearest'});
    setTimeout(() => f.name.focus(), 300);
}

function cityCenter(name) {
    const f = GEO.cities.features.find(x => x.properties.name === name);
    if (!f) return null;
    const ring = (f.geometry.type === 'Polygon' ? f.geometry.coordinates : f.geometry.coordinates[0])[0];
    const xs = ring.map(p => p[0]), ys = ring.map(p => p[1]);
    return [(Math.min(...ys) + Math.max(...ys)) / 2, (Math.min(...xs) + Math.max(...xs)) / 2];
}

function closeForm() {
    $('#formWrap').classList.remove('open');
    $('#addBtn').style.display = '';
    editingId = null;
    stopPick();
    setGhost(null);
}

function renderPlaceImages(place) {
    const list = $('#placeImageList');
    if (!place) {
        list.innerHTML = '';
        return;
    }
    list.innerHTML = (place.images || []).map(image => `<div class="image-manager-item"><img src="${esc(image.url)}" alt="${esc(image.originalName || 'Zdjęcie miejsca')}"><span>${esc(image.originalName || 'Zdjęcie')}</span><button type="button" class="tool del-image" data-image-id="${image.id}" aria-label="Usuń zdjęcie">${ICON.trash}</button></div>`).join('') || '<small>To miejsce nie ma jeszcze zdjęć.</small>';
    list.querySelectorAll('.del-image').forEach(button => button.onclick = async () => {
        $('#imageErr').textContent = '';
        try {
            await api('DELETE', `/api/place-images/${button.dataset.imageId}`);
            place.images = place.images.filter(image => image.id !== +button.dataset.imageId);
            renderPlaceImages(place);
            if (activeId === place.id) select(place.id);
        } catch (ex) {
            $('#imageErr').textContent = ex.message;
        }
    });
}

$('#uploadPlaceImage').onclick = async () => {
    const place = places.find(p => p.id === editingId), file = $('#placeImageFile').files[0];
    $('#imageErr').textContent = '';
    if (!place) return;
    if (!file) return ($('#imageErr').textContent = 'Wybierz zdjęcie.');
    const body = new FormData();
    body.append('file', file);
    const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value ?? '';
    try {
        const res = await fetch(`/api/place-images/${place.id}/upload`, {
            method: 'POST',
            headers: {'RequestVerificationToken': token},
            body
        });
        if (!res.ok) throw new Error(await apiErrorMessage(res));
        const image = await res.json();
        place.images = [...(place.images || []), {id: image.id, url: image.url, originalName: image.originalName}];
        $('#placeImageFile').value = '';
        renderPlaceImages(place);
        if (activeId === place.id) select(place.id);
    } catch (ex) {
        $('#imageErr').textContent = ex.message;
    }
};

$('#addBtn').onclick = () => openForm(null);
$('#cancelBtn').onclick = closeForm;
$('#placeForm').addEventListener('submit', async e => {
    e.preventDefault();
    const f = e.target, err = $('#formErr');
    err.textContent = '';

    const lat = parseFloat(String(f.lat.value).replace(',', '.')),
        lon = parseFloat(String(f.lon.value).replace(',', '.'));
    const cityId = Number(f.city.value);
    const cityName = cityOptions.find(c => c.id === cityId)?.name;

    if (!f.name.value.trim()) return (err.textContent = 'Podaj nazwę miejsca.', f.name.focus());
    if (!cityId) return (err.textContent = 'Wybierz miasto.');
    if (!(lat >= 49 && lat <= 54.9 && lon >= 14.1 && lon <= 24.2)) return (err.textContent = 'Współrzędne muszą wskazywać miejsce w Polsce — użyj „Wskaż na mapie”.');
    if (isCityAdmin) {
        const cf = GEO.cities.features.find(x => x.properties.name === cityName);
        if (cf && !inFeature([lon, lat], cf)) return (err.textContent = `To miejsce leży poza granicą miasta ${cityName}. Wskaż punkt w jego obrębie.`);
    }

    const body = {
        name: f.name.value.trim(),
        description: f.desc.value.trim() || null,
        latitude: lat,
        longitude: lon,
        cityId,
        categoryId: Number(f.category.value)
    };

    const isEdit = editingId !== null;
    const saveBtn = $('#saveBtn');
    saveBtn.disabled = true;

    try {
        const saved = isEdit
            ? await api('PUT', `/api/places/${editingId}`, body)
            : await api('POST', '/api/places', body);

        const place = {...toMapPlace(saved), desc: saved.desc ?? '', images: saved.images, detailsLoaded: true};
        const i = places.findIndex(p => p.id === place.id);
        if (i >= 0) places[i] = place; else places.push(place);

        refreshAll();
        select(place.id);

        if (isEdit) {
            toast('Zapisano zmiany');
            closeForm();
        } else {
            // Zdjęcia dodaje się do istniejącego miejsca, więc po dodaniu od razu otwieramy jego edycję.
            toast('Dodano miejsce — możesz teraz dodać zdjęcia');
            openForm(place);
        }
    } catch (ex) {
        err.textContent = ex.message;
    } finally {
        saveBtn.disabled = false;
    }
});
$('#pickBtn').onclick = () => picking ? stopPick() : startPick();

function startPick() {
    if (isCityAdmin) {
        const c = cityCenter(myCities[0]);
        if (c) map.flyTo([c[0], c[1]], 12);
    }
    picking = true;
    $('#map').classList.add('picking');
    $('#pickHint').classList.add('show');
    $('#pickBtn').classList.add('dark');
    $('#sheet').classList.remove('open');
}

function stopPick() {
    picking = false;
    $('#map').classList.remove('picking');
    $('#pickHint').classList.remove('show');
    $('#pickBtn').classList.remove('dark');
}

function pickAt(ll) {
    const f = $('#placeForm');
    f.lat.value = ll.lat.toFixed(4);
    f.lon.value = ll.lng.toFixed(4);
    const c = cityAt(ll.lng, ll.lat);
    if (isCityAdmin) {
        $('#formErr').textContent = c && myCities.includes(c) ? '' : `Uwaga: ten punkt jest poza granicą miasta ${myCities[0]}.`;
    } else {
        const match = cityOptions.find(x => x.name === c);
        if (match) {
            f.city.value = match.id;
            syncRegion();
        }
    }
    setGhost([ll.lng, ll.lat]);
    stopPick();
}

function setGhost(lonlat) {
    if (ghost) {
        ghost.remove();
        ghost = null;
    }
    if (!lonlat) return;
    ghost = L.marker([lonlat[1], lonlat[0]], {
        icon: pinIcon('none', 'ghost'),
        interactive: false,
        keyboard: false
    }).addTo(map);
}

['lat', 'lon'].forEach(n => $('#placeForm')[n].addEventListener('input', () => {
    const f = $('#placeForm'), la = parseFloat(f.lat.value), lo = parseFloat(f.lon.value);
    if (la && lo) setGhost([lo, la]);
}));

function refreshAll() {
    renderPins();
    renderPopular();
    renderFavs();
    renderManage();
}

const toMapPlace = p => ({
    id: p.id,
    name: p.name,
    category: p.category,
    categoryId: p.categoryId,
    city: p.city,
    cityId: p.cityId,
    region: p.region,
    lat: p.lat,
    lon: p.lon,
    desc: '',
    tags: '',
    pop: 0
});

async function loadPlaces() {
    const res = await fetch('/api/places');

    if (!res.ok) {
        throw new Error(`GET /api/places: ${res.status}`);
    }

    places = (await res.json()).map(toMapPlace);
}

async function loadLookups() {
    const [catsRes, citiesRes] = await Promise.all([
        fetch('/api/categories'),
        fetch('/api/cities')
    ]);

    if (!catsRes.ok || !citiesRes.ok) {
        throw new Error(`API: categories ${catsRes.status}, cities ${citiesRes.status}`);
    }

    categoryOptions = await catsRes.json();
    cityOptions = await citiesRes.json();
}

async function loadSavedIds() {
    if (!session || !canSave) return;
    const res = await fetch('/api/saved/ids');
    if (res.ok) favs = new Set(await res.json());
}

async function init() {
    renderWho();

    try {
        await Promise.all([loadPlaces(), loadSavedIds(), canEditPlaces ? loadLookups() : null]);
    } catch (e) {
        console.error(e);
        toast('Nie udało się wczytać miejsc. Odśwież stronę.');
    }

    if (canEditPlaces) renderFormOptions();
    refreshAll();
    updateArea(false);
    fitArea(0);

    const startId = Number(new URLSearchParams(location.search).get('miejsce'));
    if (places.some(p => p.id === startId)) {
        setTimeout(() => select(startId), 400);
    }
}

init();