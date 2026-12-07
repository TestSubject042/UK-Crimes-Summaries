const radiusMetres = 1609; //roughly 1 mile
let isSearching = false;
let latitudeInput;
let longitudeInput;
let marker = null;
let circle = null;
let map;

// protect against back button cache loading
window.addEventListener('pageshow', function (e) {
    if (e.persisted) setSearching(false);
});

$(document).ready(function () {
    setupMap();

    $('#frmSearch').on('submit', function () {
        // Don't enter the loading state if client-side validation failed
        if ($(this).valid && !$(this).valid()) return;

        setSearching(true);
    });

    map.on('click', function (e) {
        if (isSearching) return;
        setInputs(e.latlng.lat, e.latlng.lng);
        placeMarker(e.latlng.lat, e.latlng.lng, false);
    });
});

function setupMap() {
    latitudeInput = document.getElementById('latitude');
    longitudeInput = document.getElementById('longitude');

    map = L.map('leaflet-map').setView([54.5, -3], 6); // centred on the UK

    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    }).addTo(map);

    // Automatically fill inputs when clicking on the map
    map.on('click', function (e) {
        setInputs(e.latlng.lat, e.latlng.lng);
        placeMarker(e.latlng.lat, e.latlng.lng, false);
    });

    latitudeInput.addEventListener('change', () => syncFromInputs(true));
    longitudeInput.addEventListener('change', () => syncFromInputs(true));

    // Browser geolocation
    document.getElementById('useMyLocation').addEventListener('click', function () {
        if (!navigator.geolocation) return;
        navigator.geolocation.getCurrentPosition(function (pos) {
            setInputs(pos.coords.latitude, pos.coords.longitude);
            placeMarker(pos.coords.latitude, pos.coords.longitude, true);
        });
    });

    // After a postback, restore the marker
    syncFromInputs(true);
}

function placeMarker(lat, lng, zoomIn) {
    const latlng = [lat, lng];
    if (marker) {
        marker.setLatLng(latlng);
        circle.setLatLng(latlng);
    } else {
        marker = L.marker(latlng).addTo(map);
        circle = L.circle(latlng, { radius: radiusMetres }).addTo(map);
    }
    if (zoomIn) map.setView(latlng, 14);
}

function setInputs(lat, lng) {
    latitudeInput.value = lat.toFixed(6);
    longitudeInput.value = lng.toFixed(6);
    
    [latitudeInput, longitudeInput].forEach(el => {
        el.dispatchEvent(new Event('input', { bubbles: true }));
    });
}

// Update the map based on inputs
function syncFromInputs(zoomIn) {
    const lat = parseFloat(latitudeInput.value);
    const lng = parseFloat(longitudeInput.value);
    if (!isNaN(lat) && !isNaN(lng) && lat >= -90 && lat <= 90 && lng >= -180 && lng <= 180) {
        placeMarker(lat, lng, zoomIn);
    }
}

function setSearching(searching) {
    isSearching = searching;

    const form = document.getElementById('frmSearch');
    const button = document.getElementById('btnSearch');
    const spinner = button.querySelector('.spinner-border');
    const text = button.querySelector('.button-text');

    spinner.classList.toggle('d-none', !searching);
    text.textContent = searching ? 'Searching...' : 'Search';

    setTimeout(() => {
        form.querySelectorAll('input, button').forEach(el => el.disabled = searching);
        document.getElementById('useMyLocation').disabled = searching;
    }, 0);
}