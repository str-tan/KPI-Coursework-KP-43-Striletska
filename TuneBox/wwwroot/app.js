const API_BASE = '/api';

// Стан застосунку
let artistsCache = [];
let activeArtistFilterId = null;
let notificationTimer = null;

// DOM — загальні елементи
const notificationEl = document.getElementById('notification');
const artistsCountEl = document.getElementById('artists-count');
const songsCountEl = document.getElementById('songs-count');

// DOM — виконавці
const artistForm = document.getElementById('artist-form');
const artistFormTitle = document.getElementById('artist-form-title');
const artistIdInput = document.getElementById('artist-id');
const artistNameInput = document.getElementById('artist-name');
const artistCountryInput = document.getElementById('artist-country');
const artistSubmitBtn = document.getElementById('artist-submit-btn');
const artistCancelBtn = document.getElementById('artist-cancel-btn');
const artistsListEl = document.getElementById('artists-list');
const searchArtistIdInput = document.getElementById('search-artist-id');

// DOM — пісні
const songForm = document.getElementById('song-form');
const songFormTitle = document.getElementById('song-form-title');
const songIdInput = document.getElementById('song-id');
const songTitleInput = document.getElementById('song-title');
const songDurationInput = document.getElementById('song-duration');
const songGenreInput = document.getElementById('song-genre');
const songArtistSelect = document.getElementById('song-artist-id');
const songSubmitBtn = document.getElementById('song-submit-btn');
const songCancelBtn = document.getElementById('song-cancel-btn');
const songsGridEl = document.getElementById('songs-grid');
const searchSongIdInput = document.getElementById('search-song-id');
const songsFilterBadge = document.getElementById('songs-filter-badge');
const songsFilterText = document.getElementById('songs-filter-text');

// ДОПОМІЖНІ ФУНКЦІЇ 

function showNotification(message, type = 'success') {
    notificationEl.textContent = message;
    notificationEl.className = `toast ${type}`;
    clearTimeout(notificationTimer);
    notificationTimer = setTimeout(() => {
        notificationEl.classList.add('hidden');
    }, 5000);
}

function escapeHtml(value) {
    return String(value ?? '')
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;');
}

function formatDuration(seconds) {
    const mins = Math.floor(seconds / 60);
    const secs = seconds % 60;
    return `${mins}:${String(secs).padStart(2, '0')} (${seconds} с)`;
}


async function apiRequest(url, options = {}) {
    const response = await fetch(url, {
        ...options,
        headers: {
            'Content-Type': 'application/json',
            ...(options.headers || {})
        }
    });

    if (!response.ok) {
        const rawText = await response.text();
        let errorMessage = `Помилка HTTP ${response.status}`;

        if (rawText) {
            try {
                const parsed = JSON.parse(rawText);

                if (parsed.errors) {
                    errorMessage = Object.values(parsed.errors)
                        .flat()
                        .join(' ');
                } else if (parsed.title) {
                    errorMessage = parsed.title;
                } else if (typeof parsed === 'string') {
                    errorMessage = parsed;
                } else {
                    errorMessage = rawText;
                }
            } catch {
                errorMessage = rawText;
            }
        }

        throw new Error(errorMessage);
    }

    if (response.status === 204) {
        return null;
    }

    const responseText = await response.text();

    return responseText ? JSON.parse(responseText) : null;
}


// ARTISTS 

async function loadArtists() {
    try {
        const artists = await apiRequest(`${API_BASE}/Artists`);
        artistsCache = artists || [];
        artistsCountEl.textContent = artistsCache.length;
        renderArtists(artistsCache);
        populateArtistSelect(artistsCache);
    } catch (error) {
        showNotification(`Не вдалося завантажити виконавців: ${error.message}`, 'error');
    }
}

async function findArtistById() {
    const id = Number(searchArtistIdInput.value);
    if (!id) {
        showNotification('Введіть коректний ID виконавця.', 'error');
        return;
    }

    try {
        const artist = await apiRequest(`${API_BASE}/Artists/${id}`);
        renderArtists([artist]);
        showNotification(`Знайдено виконавця #${id}: ${artist.name}`);
    } catch (error) {
        showNotification(`Пошук виконавця: ${error.message}`, 'error');
    }
}

function renderArtists(artists) {
    if (!artists || artists.length === 0) {
        artistsListEl.innerHTML = '<div class="empty-state">Виконавців поки немає</div>';
        return;
    }

    artistsListEl.innerHTML = artists.map(artist => {
        const isActive = activeArtistFilterId === artist.id ? 'active' : '';
        return `
            <article class="artist-card ${isActive}" data-artist-card-id="${artist.id}">
                <div class="artist-card-top">
                    <div>
                        <div class="artist-name">${escapeHtml(artist.name)}</div>
                        <div class="artist-country">${escapeHtml(artist.country)}</div>
                    </div>
                    <span class="id-badge">#${artist.id}</span>
                </div>
                <div class="card-actions">
                    <button type="button"class="btn btn-sky btn-sm" data-action="songs" data-id="${artist.id}">Пісні</button>
                    <button type="button" class="btn btn-ghost btn-sm" data-action="edit" data-id="${artist.id}">Редагувати</button>
                    <button type="button" class="btn btn-danger-ghost btn-sm" data-action="delete" data-id="${artist.id}">Видалити</button>
                </div>
            </article>
        `;
    }).join('');
}

function populateArtistSelect(artists) {
    const selectedValue = songArtistSelect.value;
    songArtistSelect.innerHTML = '<option value="">— Обрати виконавця —</option>' +
        artists.map(a => `<option value="${a.id}">${escapeHtml(a.name)} (#${a.id})</option>`).join('');
    if (selectedValue) {
        songArtistSelect.value = selectedValue;
    }
}

function startEditArtist(id) {
    const artist = artistsCache.find(a => a.id === id);
    if (!artist) return;

    artistIdInput.value = artist.id;
    artistNameInput.value = artist.name;
    artistCountryInput.value = artist.country;
    artistFormTitle.textContent = `Редагування виконавця #${artist.id}`;
    artistSubmitBtn.textContent = 'Зберегти';
    artistCancelBtn.classList.remove('hidden');
    artistNameInput.focus();
}

function resetArtistForm() {
    artistForm.reset();
    artistIdInput.value = '';
    artistFormTitle.textContent = 'Новий виконавець';
    artistSubmitBtn.textContent = 'Додати';
    artistCancelBtn.classList.add('hidden');
}

async function handleArtistSubmit(event) {
    event.preventDefault();
    const id = artistIdInput.value;
    const payload = {
        name: artistNameInput.value.trim(),
        country: artistCountryInput.value.trim()
    };

    try {
        if (id) {
            await apiRequest(`${API_BASE}/Artists/${id}`, {
                method: 'PUT',
                body: JSON.stringify(payload)
            });
            showNotification(`Виконавця #${id} успішно оновлено.`);
        } else {
            const created = await apiRequest(`${API_BASE}/Artists`, {
                method: 'POST',
                body: JSON.stringify(payload)
            });
            showNotification(`Виконавця "${created.name}" (#${created.id}) створено.`);
        }

        resetArtistForm();
        await loadArtists();
        await refreshSongsView();
    } catch (error) {
        showNotification(error.message, 'error');
    }
}

async function deleteArtist(id) {
    if (!confirm(`Видалити виконавця #${id} разом з усіма його піснями?`)) return;

    try {
        await apiRequest(`${API_BASE}/Artists/${id}`, { method: 'DELETE' });
        showNotification(`Виконавця #${id} видалено.`);
        if (activeArtistFilterId === id) {
            clearArtistFilter();
        }
        await loadArtists();
        await refreshSongsView();
    } catch (error) {
        showNotification(error.message, 'error');
    }
}

async function deleteAllArtists() {
    if (!confirm('Видалити ВСІХ виконавців (та пов’язані пісні)?')) return;

    try {
        await apiRequest(`${API_BASE}/Artists`, { method: 'DELETE' });
        showNotification('Усіх виконавців видалено.');
        clearArtistFilter();
        await loadArtists();
        await loadSongs();
    } catch (error) {
        showNotification(error.message, 'error');
    }
}

// SONGS 

async function loadSongs() {
    try {
        const songs = await apiRequest(`${API_BASE}/Songs`);
        songsCountEl.textContent = (songs || []).length;
        renderSongs(songs || []);
    } catch (error) {
        showNotification(`Не вдалося завантажити пісні: ${error.message}`, 'error');
    }
}

async function loadSongsByArtist(artistId) {
    try {
        const songs = await apiRequest(`${API_BASE}/Artists/${artistId}/songs`);
        activeArtistFilterId = artistId;

        const artist = artistsCache.find(a => a.id === artistId);
        songsFilterText.textContent = `Виконавець: ${artist ? artist.name : `#${artistId}`}`;
        songsFilterBadge.classList.remove('hidden');

        renderArtists(artistsCache);
        renderSongs(songs || []);
    } catch (error) {
        showNotification(`Не вдалося завантажити пісні виконавця: ${error.message}`, 'error');
    }
}

async function refreshSongsView() {
    if (activeArtistFilterId !== null) {
        await loadSongsByArtist(activeArtistFilterId);
    } else {
        await loadSongs();
    }
}

function clearArtistFilter() {
    activeArtistFilterId = null;
    songsFilterBadge.classList.add('hidden');
    renderArtists(artistsCache);
}

async function findSongById() {
    const id = Number(searchSongIdInput.value);
    if (!id) {
        showNotification('Введіть коректний ID пісні.', 'error');
        return;
    }

    try {
        const song = await apiRequest(`${API_BASE}/Songs/${id}`);
        clearArtistFilter();
        renderSongs([song]);
        showNotification(`Знайдено пісню #${id}: ${song.title}`);
    } catch (error) {
        showNotification(`Пошук пісні: ${error.message}`, 'error');
    }
}

function renderSongs(songs) {
    if (!songs || songs.length === 0) {
        songsGridEl.innerHTML = '<div class="empty-state">Пісень не знайдено</div>';
        return;
    }

    songsGridEl.innerHTML = songs.map(song => {
        const artist = artistsCache.find(a => a.id === song.artistId);
        const artistLabel = artist ? escapeHtml(artist.name) : `Виконавець #${song.artistId}`;

        return `
            <article class="song-card">
                <div>
                    <div class="song-header">
                        <h3 class="song-title">${escapeHtml(song.title)}</h3>
                        <span class="id-badge">#${song.id}</span>
                    </div>
                    <div class="song-artist">${artistLabel}</div>
                </div>
                <div class="song-meta">
                    <span class="genre-tag">${escapeHtml(song.genre)}</span>
                    <span class="duration-text">${formatDuration(song.duration)}</span>
                </div>
                <div class="card-actions">
                    <button type="button" class="btn btn-ghost btn-sm" data-action="edit" data-id="${song.id}">Редагувати</button>
                    <button type="button" class="btn btn-danger-ghost btn-sm" data-action="delete" data-id="${song.id}">Видалити</button>
                </div>
            </article>
        `;
    }).join('');
}

async function startEditSong(id) {
    try {
        const song = await apiRequest(`${API_BASE}/Songs/${id}`);
        songIdInput.value = song.id;
        songTitleInput.value = song.title;
        songDurationInput.value = song.duration;
        songGenreInput.value = song.genre;
        songArtistSelect.value = song.artistId;

        songFormTitle.textContent = `Редагування пісні #${song.id}`;
        songSubmitBtn.textContent = 'Зберегти зміни';
        songCancelBtn.classList.remove('hidden');
        songTitleInput.focus();
    } catch (error) {
        showNotification(error.message, 'error');
    }
}

function resetSongForm() {
    songForm.reset();
    songIdInput.value = '';
    songFormTitle.textContent = 'Нова пісня';
    songSubmitBtn.textContent = 'Додати пісню';
    songCancelBtn.classList.add('hidden');
}

async function handleSongSubmit(event) {
    event.preventDefault();
    const id = songIdInput.value;
    const payload = {
        title: songTitleInput.value.trim(),
        duration: Number(songDurationInput.value),
        genre: songGenreInput.value.trim(),
        artistId: Number(songArtistSelect.value)
    };

    try {
        if (id) {
            await apiRequest(`${API_BASE}/Songs/${id}`, {
                method: 'PUT',
                body: JSON.stringify(payload)
            });
            showNotification(`Пісню #${id} успішно оновлено.`);
        } else {
            const created = await apiRequest(`${API_BASE}/Songs`, {
                method: 'POST',
                body: JSON.stringify(payload)
            });
            showNotification(`Пісню "${created.title}" (#${created.id}) створено.`);
        }

        resetSongForm();
        await refreshSongsView();
        // Оновлюємо загальний лічильник пісень у шапці
        const allSongs = await apiRequest(`${API_BASE}/Songs`);
        songsCountEl.textContent = (allSongs || []).length;
    } catch (error) {
        showNotification(error.message, 'error');
    }
}

async function deleteSong(id) {
    if (!confirm(`Видалити пісню #${id}?`)) return;

    try {
        await apiRequest(`${API_BASE}/Songs/${id}`, { method: 'DELETE' });
        showNotification(`Пісню #${id} видалено.`);
        await refreshSongsView();
        const allSongs = await apiRequest(`${API_BASE}/Songs`);
        songsCountEl.textContent = (allSongs || []).length;
    } catch (error) {
        showNotification(error.message, 'error');
    }
}

async function deleteAllSongs() {
    if (!confirm('Видалити ВСІ пісні з бібліотеки?')) return;

    try {
        await apiRequest(`${API_BASE}/Songs`, { method: 'DELETE' });
        showNotification('Усі пісні видалено.');
        clearArtistFilter();
        await loadSongs();
    } catch (error) {
        showNotification(error.message, 'error');
    }
}

// ОБРОБНИКИ ПОДІЙ 

artistForm.addEventListener('submit', handleArtistSubmit);
artistCancelBtn.addEventListener('click', resetArtistForm);
document.getElementById('btn-find-artist').addEventListener('click', findArtistById);
document.getElementById('btn-reset-artists').addEventListener('click', () => {
    searchArtistIdInput.value = '';
    loadArtists();
});
document.getElementById('btn-delete-all-artists').addEventListener('click', deleteAllArtists);

artistsListEl.addEventListener('click', (event) => {
    const btn = event.target.closest('button[data-action]');
    if (btn) {
        const id = Number(btn.dataset.id);
        if (btn.dataset.action === 'songs') loadSongsByArtist(id);
        if (btn.dataset.action === 'edit') startEditArtist(id);
        if (btn.dataset.action === 'delete') deleteArtist(id);
        return;
    }

    // Клік по самій картці виконавця фільтрує його пісні
    const card = event.target.closest('.artist-card[data-artist-card-id]');
    if (card) {
        loadSongsByArtist(Number(card.dataset.artistCardId));
    }
});

songForm.addEventListener('submit', handleSongSubmit);
songCancelBtn.addEventListener('click', resetSongForm);
document.getElementById('btn-find-song').addEventListener('click', findSongById);
document.getElementById('btn-reset-songs').addEventListener('click', () => {
    searchSongIdInput.value = '';
    clearArtistFilter();
    loadSongs();
});
document.getElementById('btn-clear-artist-filter').addEventListener('click', () => {
    clearArtistFilter();
    loadSongs();
});
document.getElementById('btn-delete-all-songs').addEventListener('click', deleteAllSongs);

songsGridEl.addEventListener('click', (event) => {
    const btn = event.target.closest('button[data-action]');
    if (!btn) return;
    const id = Number(btn.dataset.id);
    if (btn.dataset.action === 'edit') startEditSong(id);
    if (btn.dataset.action === 'delete') deleteSong(id);
});

// Початкове завантаження даних
(async function init() {
    await loadArtists();
    await loadSongs();
})();