using AutoMapper;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TuneBox.DTOs;
using TuneBox.Models;
using TuneBox.Options;
using TuneBox.Repositories.Interfaces;

namespace TuneBox.Services
{
    public class SongService
    {
        // Ключі кешу
        private const string AllSongsCacheKey = "songs_all";
        private const string AllPlaylistsCacheKey = "playlists_all";
        private static string SongCacheKey(int id) => $"song_{id}";
        private static string ArtistSongsCacheKey(int artistId) => $"artist_{artistId}_songs";

        private readonly ISongRepository _songRepository;
        private readonly IArtistRepository _artistRepository;
        private readonly IMapper _mapper;
        private readonly IMemoryCache _cache;
        private readonly IOptionsMonitor<TuneBoxOptions> _optionsMonitor;
        private readonly ILogger<SongService> _logger;

        public SongService(
            ISongRepository songRepository,
            IArtistRepository artistRepository,
            IMapper mapper,
            IMemoryCache cache,
            IOptionsMonitor<TuneBoxOptions> optionsMonitor,
            ILogger<SongService> logger)
        {
            _songRepository = songRepository;
            _artistRepository = artistRepository;
            _mapper = mapper;
            _cache = cache;
            _optionsMonitor = optionsMonitor;
            _logger = logger;
        }


        public IEnumerable<SongResponseDto> GetAllSongs()
        {
            if (_cache.TryGetValue(AllSongsCacheKey, out IEnumerable<SongResponseDto>? cachedSongs)
                && cachedSongs != null)
            {
                _logger.LogInformation("Cache HIT: Returning all songs from cache");
                return cachedSongs;
            }

            _logger.LogInformation("Cache MISS: Loading all songs from repository");
            var songs = _songRepository.GetAll();
            var result = _mapper.Map<IEnumerable<SongResponseDto>>(songs);

            // Збереження результату в кеш на час із поточної конфігурації
            var cacheDuration = _optionsMonitor.CurrentValue.CacheDurationSeconds;
            _cache.Set(AllSongsCacheKey, result, TimeSpan.FromSeconds(cacheDuration));
            return result;
        }


        public SongResponseDto? GetSongById(int id)
        {
            var cacheKey = SongCacheKey(id);
            if (_cache.TryGetValue(cacheKey, out SongResponseDto? cachedSong))
            {
                _logger.LogInformation("Cache HIT: Returning song {SongId} from cache", id);
                return cachedSong;
            }

            _logger.LogInformation("Cache MISS: Loading song {SongId} from repository", id);
            var song = _songRepository.GetById(id);
            if (song == null) return null;

            var result = _mapper.Map<SongResponseDto>(song);
            var cacheDuration = _optionsMonitor.CurrentValue.CacheDurationSeconds;
            _cache.Set(cacheKey, result, TimeSpan.FromSeconds(cacheDuration));
            return result;
        }

        // Багатокритеріальний пошук та фільтрація пісень
        public IEnumerable<SongResponseDto> SearchSongs(
            string? query = null,
            string? genre = null,
            int? artistId = null,
            int? minDuration = null,
            int? maxDuration = null)
        {
            if (minDuration.HasValue && minDuration.Value < 0)
            {
                throw new ArgumentException("Minimum duration cannot be negative.", nameof(minDuration));
            }

            if (maxDuration.HasValue && maxDuration.Value < 0)
            {
                throw new ArgumentException("Maximum duration cannot be negative.", nameof(maxDuration));
            }

            if (minDuration.HasValue && maxDuration.HasValue && minDuration.Value > maxDuration.Value)
            {
                throw new ArgumentException("Minimum duration cannot exceed maximum duration.");
            }

            var songs = _songRepository.GetAll();

            if (!string.IsNullOrWhiteSpace(query))
            {
                var trimmedQuery = query.Trim();
                songs = songs.Where(s =>
                    s.Title.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase) ||
                    (s.Artist != null && s.Artist.Name.Contains(trimmedQuery, StringComparison.OrdinalIgnoreCase)));
            }

            if (!string.IsNullOrWhiteSpace(genre))
            {
                var trimmedGenre = genre.Trim();
                songs = songs.Where(s => string.Equals(s.Genre.Trim(), trimmedGenre, StringComparison.OrdinalIgnoreCase));
            }

            if (artistId.HasValue)
            {
                songs = songs.Where(s => s.ArtistId == artistId.Value);
            }

            if (minDuration.HasValue)
            {
                songs = songs.Where(s => s.Duration >= minDuration.Value);
            }

            if (maxDuration.HasValue)
            {
                songs = songs.Where(s => s.Duration <= maxDuration.Value);
            }

            return _mapper.Map<IEnumerable<SongResponseDto>>(songs.ToList());
        }

        public (SongResponseDto? SongDto, string? ErrorMessage) CreateSong(SongCreateUpdateDto newSongDto)
        {
            if (!_artistRepository.Exists(newSongDto.ArtistId))
            {
                return (null, $"Artist with ID {newSongDto.ArtistId} does not exist.");
            }

            var options = _optionsMonitor.CurrentValue;

            // Перевірка мінімальної тривалості пісні з поточної конфігурації
            if (newSongDto.Duration < options.MinSongDurationSeconds)
            {
                _logger.LogWarning(
                    "Blocked song creation: duration {Duration}s is below MinSongDurationSeconds ({MinLimit}s)",
                    newSongDto.Duration, options.MinSongDurationSeconds);

                return (null, $"Song duration ({newSongDto.Duration}s) must be at least {options.MinSongDurationSeconds}s.");
            }

            // Перевірка максимальної тривалості пісні з поточної конфігурації
            if (newSongDto.Duration > options.MaxSongDurationSeconds)
            {
                _logger.LogWarning(
                    "Blocked song creation: duration {Duration}s exceeds MaxSongDurationSeconds ({Limit}s)",
                    newSongDto.Duration, options.MaxSongDurationSeconds);

                return (null, $"Song duration ({newSongDto.Duration}s) exceeds the maximum allowed limit ({options.MaxSongDurationSeconds}s).");
            }

            var artistSongs = _songRepository.GetByArtistId(newSongDto.ArtistId).ToList();

            // Перевірка ліміту кількості пісень у виконавця
            if (artistSongs.Count >= options.MaxSongsPerArtist)
            {
                _logger.LogWarning(
                    "Blocked song creation for artist {ArtistId}: reached MaxSongsPerArtist limit ({Limit})",
                    newSongDto.ArtistId, options.MaxSongsPerArtist);

                return (null, $"Artist with ID {newSongDto.ArtistId} already has the maximum allowed number of songs ({options.MaxSongsPerArtist}).");
            }

            // Перевірка на дублікат назви пісні в межах одного виконавця
            var normalizedTitle = newSongDto.Title.Trim();
            if (artistSongs.Any(s => string.Equals(s.Title.Trim(), normalizedTitle, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning(
                    "Blocked song creation for artist {ArtistId}: duplicate title '{Title}'",
                    newSongDto.ArtistId, normalizedTitle);

                return (null, $"Artist with ID {newSongDto.ArtistId} already has a song titled '{normalizedTitle}'.");
            }

            var song = _mapper.Map<Song>(newSongDto);
            song.Title = normalizedTitle;
            song.Genre = newSongDto.Genre.Trim();

            _songRepository.Add(song);

            // Інвалідація кешу списку пісень та пісень виконавця
            _cache.Remove(AllSongsCacheKey);
            _cache.Remove(ArtistSongsCacheKey(song.ArtistId));

            return (_mapper.Map<SongResponseDto>(song), null);
        }


        public (bool IsSuccess, bool IsNotFound, string? ErrorMessage) UpdateSong(int id, SongCreateUpdateDto updatedSongDto)
        {
            var existingSong = _songRepository.GetById(id);
            if (existingSong == null) return (false, true, null);

            if (!_artistRepository.Exists(updatedSongDto.ArtistId))
            {
                return (false, false, $"Artist with ID {updatedSongDto.ArtistId} does not exist.");
            }

            var options = _optionsMonitor.CurrentValue;

            // Перевірка мінімальної тривалості пісні з поточної конфігурації
            if (updatedSongDto.Duration < options.MinSongDurationSeconds)
            {
                _logger.LogWarning(
                    "Blocked updating song {SongId}: duration {Duration}s is below MinSongDurationSeconds ({MinLimit}s)",
                    id, updatedSongDto.Duration, options.MinSongDurationSeconds);

                return (false, false, $"Song duration ({updatedSongDto.Duration}s) must be at least {options.MinSongDurationSeconds}s.");
            }

            // Перевірка максимальної тривалості пісні з поточної конфігурації
            if (updatedSongDto.Duration > options.MaxSongDurationSeconds)
            {
                _logger.LogWarning(
                    "Blocked updating song {SongId}: duration {Duration}s exceeds MaxSongDurationSeconds ({Limit}s)",
                    id, updatedSongDto.Duration, options.MaxSongDurationSeconds);

                return (false, false, $"Song duration ({updatedSongDto.Duration}s) exceeds the maximum allowed limit ({options.MaxSongDurationSeconds}s).");
            }

            var targetArtistSongs = _songRepository.GetByArtistId(updatedSongDto.ArtistId).ToList();

            // Якщо пісню переносять до іншого виконавця — перевіряємо його ліміт пісень
            var oldArtistId = existingSong.ArtistId;
            if (oldArtistId != updatedSongDto.ArtistId && targetArtistSongs.Count >= options.MaxSongsPerArtist)
            {
                _logger.LogWarning(
                    "Blocked moving song {SongId} to artist {ArtistId}: reached MaxSongsPerArtist limit ({Limit})",
                    id, updatedSongDto.ArtistId, options.MaxSongsPerArtist);

                return (false, false, $"Artist with ID {updatedSongDto.ArtistId} already has the maximum allowed number of songs ({options.MaxSongsPerArtist}).");
            }

            // Перевірка на дублікат назви пісні у цільового виконавця (крім поточної пісні)
            var normalizedTitle = updatedSongDto.Title.Trim();
            if (targetArtistSongs.Any(s => s.Id != id && string.Equals(s.Title.Trim(), normalizedTitle, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning(
                    "Blocked updating song {SongId}: duplicate title '{Title}' for artist {ArtistId}",
                    id, normalizedTitle, updatedSongDto.ArtistId);

                return (false, false, $"Artist with ID {updatedSongDto.ArtistId} already has a song titled '{normalizedTitle}'.");
            }

            _mapper.Map(updatedSongDto, existingSong);
            existingSong.Title = normalizedTitle;
            existingSong.Genre = updatedSongDto.Genre.Trim();

            _songRepository.Update(existingSong);

            // Інвалідація кешу пісні, загального списку та списків обох виконавців
            _cache.Remove(AllSongsCacheKey);
            _cache.Remove(SongCacheKey(id));
            _cache.Remove(ArtistSongsCacheKey(oldArtistId));
            _cache.Remove(ArtistSongsCacheKey(updatedSongDto.ArtistId));
            _cache.Remove(AllPlaylistsCacheKey);

            return (true, false, null);
        }


        public bool DeleteSong(int id)
        {
            var songToRemove = _songRepository.GetById(id);
            if (songToRemove == null) return false;

            var artistId = songToRemove.ArtistId;
            _songRepository.Delete(songToRemove);

            // Інвалідація кешу пісні та пов'язаних списків
            _cache.Remove(AllSongsCacheKey);
            _cache.Remove(SongCacheKey(id));
            _cache.Remove(ArtistSongsCacheKey(artistId));
            _cache.Remove(AllPlaylistsCacheKey);

            return true;
        }


        public void DeleteAllSongs()
        {
            _songRepository.DeleteAll();

            // Повне очищення кешу в пам'яті
            if (_cache is MemoryCache memoryCache)
            {
                memoryCache.Clear();
            }
        }
    }
}