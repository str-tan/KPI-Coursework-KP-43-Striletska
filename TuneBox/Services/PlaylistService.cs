using AutoMapper;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TuneBox.DTOs;
using TuneBox.Models;
using TuneBox.Options;
using TuneBox.Repositories.Interfaces;

namespace TuneBox.Services
{
    public class PlaylistService
    {
        private const string AllPlaylistsCacheKey = "playlists_all";
        private static string PlaylistCacheKey(int id) => $"playlist_{id}";

        private readonly IPlaylistRepository _playlistRepository;
        private readonly ISongRepository _songRepository;
        private readonly IMapper _mapper;
        private readonly IMemoryCache _cache;
        private readonly IOptionsMonitor<TuneBoxOptions> _optionsMonitor;
        private readonly ILogger<PlaylistService> _logger;

        public PlaylistService(
            IPlaylistRepository playlistRepository,
            ISongRepository songRepository,
            IMapper mapper,
            IMemoryCache cache,
            IOptionsMonitor<TuneBoxOptions> optionsMonitor,
            ILogger<PlaylistService> logger)
        {
            _playlistRepository = playlistRepository;
            _songRepository = songRepository;
            _mapper = mapper;
            _cache = cache;
            _optionsMonitor = optionsMonitor;
            _logger = logger;
        }

        public IEnumerable<PlaylistResponseDto> GetAllPlaylists()
        {
            if (_cache.TryGetValue(AllPlaylistsCacheKey, out IEnumerable<PlaylistResponseDto>? cached)
                && cached != null)
            {
                _logger.LogInformation("Cache HIT: Returning all playlists from cache");
                return cached;
            }

            _logger.LogInformation("Cache MISS: Loading all playlists from repository");
            var playlists = _playlistRepository.GetAll();
            var result = _mapper.Map<IEnumerable<PlaylistResponseDto>>(playlists);

            var cacheDuration = _optionsMonitor.CurrentValue.CacheDurationSeconds;
            _cache.Set(AllPlaylistsCacheKey, result, TimeSpan.FromSeconds(cacheDuration));
            return result;
        }

        public PlaylistResponseDto? GetPlaylistById(int id)
        {
            var cacheKey = PlaylistCacheKey(id);
            if (_cache.TryGetValue(cacheKey, out PlaylistResponseDto? cached))
            {
                _logger.LogInformation("Cache HIT: Returning playlist {PlaylistId} from cache", id);
                return cached;
            }

            _logger.LogInformation("Cache MISS: Loading playlist {PlaylistId} from repository", id);
            var playlist = _playlistRepository.GetById(id);
            if (playlist == null) return null;

            var result = _mapper.Map<PlaylistResponseDto>(playlist);
            var cacheDuration = _optionsMonitor.CurrentValue.CacheDurationSeconds;
            _cache.Set(cacheKey, result, TimeSpan.FromSeconds(cacheDuration));
            return result;
        }

        public (PlaylistResponseDto? PlaylistDto, string? ErrorMessage) CreatePlaylist(PlaylistCreateUpdateDto dto)
        {
            var normalizedName = dto.Name.Trim();
            if (_playlistRepository.GetAll().Any(p => string.Equals(p.Name.Trim(), normalizedName, StringComparison.OrdinalIgnoreCase)))
            {
                return (null, $"Playlist with name '{normalizedName}' already exists.");
            }

            var playlist = _mapper.Map<Playlist>(dto);
            playlist.Name = normalizedName;
            playlist.Description = dto.Description.Trim();
            playlist.CreatedAt = DateTime.UtcNow;

            _playlistRepository.Add(playlist);
            _cache.Remove(AllPlaylistsCacheKey);

            return (_mapper.Map<PlaylistResponseDto>(playlist), null);
        }

        public (bool IsSuccess, bool IsNotFound, string? ErrorMessage) UpdatePlaylist(int id, PlaylistCreateUpdateDto dto)
        {
            var existing = _playlistRepository.GetById(id);
            if (existing == null) return (false, true, null);

            if (existing.IsLocked)
            {
                return (false, false, "Cannot edit a locked playlist. Unlock it first.");
            }

            var normalizedName = dto.Name.Trim();
            if (_playlistRepository.GetAll().Any(p => p.Id != id && string.Equals(p.Name.Trim(), normalizedName, StringComparison.OrdinalIgnoreCase)))
            {
                return (false, false, $"Playlist with name '{normalizedName}' already exists.");
            }

            existing.Name = normalizedName;
            existing.Description = dto.Description.Trim();
            existing.IsLocked = dto.IsLocked;

            _playlistRepository.Update(existing);
            _cache.Remove(AllPlaylistsCacheKey);
            _cache.Remove(PlaylistCacheKey(id));

            return (true, false, null);
        }

        public PlaylistResponseDto? ToggleLock(int id)
        {
            var playlist = _playlistRepository.GetById(id);
            if (playlist == null) return null;

            playlist.IsLocked = !playlist.IsLocked;
            _playlistRepository.Update(playlist);

            _cache.Remove(AllPlaylistsCacheKey);
            _cache.Remove(PlaylistCacheKey(id));

            return _mapper.Map<PlaylistResponseDto>(playlist);
        }

        public (bool IsSuccess, bool IsNotFound, string? ErrorMessage) DeletePlaylist(int id)
        {
            var playlist = _playlistRepository.GetById(id);
            if (playlist == null) return (false, true, null);

            if (playlist.IsLocked)
            {
                _logger.LogWarning("Blocked deleting locked playlist {PlaylistId}", id);
                return (false, false, "Cannot delete a locked playlist. Unlock it first.");
            }

            _playlistRepository.Delete(playlist);
            _cache.Remove(AllPlaylistsCacheKey);
            _cache.Remove(PlaylistCacheKey(id));

            return (true, false, null);
        }

        // Додавання пісні до плейлиста з перевіркою блокування, дублікатів та лімітів
        public (bool IsSuccess, bool IsNotFound, string? ErrorMessage) AddSongToPlaylist(int playlistId, int songId)
        {
            var playlist = _playlistRepository.GetById(playlistId);
            if (playlist == null) return (false, true, $"Playlist with ID {playlistId} not found.");

            var song = _songRepository.GetById(songId);
            if (song == null) return (false, true, $"Song with ID {songId} not found.");

            if (playlist.IsLocked)
            {
                return (false, false, "Cannot add songs to a locked playlist.");
            }

            if (playlist.PlaylistSongs.Any(ps => ps.SongId == songId))
            {
                return (false, false, $"Song '{song.Title}' is already in playlist '{playlist.Name}'.");
            }

            var options = _optionsMonitor.CurrentValue;

            if (playlist.PlaylistSongs.Count >= options.MaxSongsPerPlaylist)
            {
                _logger.LogWarning("Blocked adding song {SongId} to playlist {PlaylistId}: reached MaxSongsPerPlaylist ({Limit})",
                    songId, playlistId, options.MaxSongsPerPlaylist);

                return (false, false, $"Playlist '{playlist.Name}' already has the maximum allowed number of songs ({options.MaxSongsPerPlaylist}).");
            }

            var currentDuration = playlist.PlaylistSongs
                .Where(ps => ps.Song != null)
                .Sum(ps => ps.Song!.Duration);

            if (currentDuration + song.Duration > options.MaxPlaylistDurationSeconds)
            {
                _logger.LogWarning("Blocked adding song {SongId} to playlist {PlaylistId}: total duration {Total}s exceeds limit ({Limit}s)",
                    songId, playlistId, currentDuration + song.Duration, options.MaxPlaylistDurationSeconds);

                return (false, false, $"Adding this song exceeds the maximum playlist duration ({options.MaxPlaylistDurationSeconds}s).");
            }

            var link = new PlaylistSong
            {
                PlaylistId = playlistId,
                SongId = songId,
                AddedAt = DateTime.UtcNow
            };

            _playlistRepository.AddSong(link);
            _cache.Remove(AllPlaylistsCacheKey);
            _cache.Remove(PlaylistCacheKey(playlistId));

            return (true, false, null);
        }

        public (bool IsSuccess, bool IsNotFound, string? ErrorMessage) RemoveSongFromPlaylist(int playlistId, int songId)
        {
            var playlist = _playlistRepository.GetById(playlistId);
            if (playlist == null) return (false, true, $"Playlist with ID {playlistId} not found.");

            if (playlist.IsLocked)
            {
                return (false, false, "Cannot remove songs from a locked playlist.");
            }

            var link = playlist.PlaylistSongs.FirstOrDefault(ps => ps.SongId == songId);
            if (link == null)
            {
                return (false, true, $"Song with ID {songId} is not in playlist {playlistId}.");
            }

            _playlistRepository.RemoveSong(link);
            _cache.Remove(AllPlaylistsCacheKey);
            _cache.Remove(PlaylistCacheKey(playlistId));

            return (true, false, null);
        }

        // Автогенерація плейлиста за жанром у межах заданої тривалості
        public (PlaylistResponseDto? PlaylistDto, string? ErrorMessage) GeneratePlaylistByGenre(GeneratePlaylistDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
            {
                throw new ArgumentException("Playlist name is required.", nameof(dto));
            }

            if (string.IsNullOrWhiteSpace(dto.Genre))
            {
                throw new ArgumentException("Genre is required.", nameof(dto));
            }

            var options = _optionsMonitor.CurrentValue;

            if (dto.MaxDurationSeconds < options.MinAutoPlaylistDurationSeconds)
            {
                throw new ArgumentException(
                    $"Maximum duration must be at least {options.MinAutoPlaylistDurationSeconds}s.",
                    nameof(dto));
            }

            if (dto.MaxDurationSeconds > options.MaxPlaylistDurationSeconds)
            {
                throw new ArgumentException(
                    $"Maximum duration cannot exceed {options.MaxPlaylistDurationSeconds}s.",
                    nameof(dto));
            }

            var normalizedName = dto.Name.Trim();
            if (_playlistRepository.GetAll().Any(p => string.Equals(p.Name.Trim(), normalizedName, StringComparison.OrdinalIgnoreCase)))
            {
                return (null, $"Playlist with name '{normalizedName}' already exists.");
            }

            var normalizedGenre = dto.Genre.Trim();
            var matchingSongs = _songRepository.GetAll()
                .Where(s => string.Equals(s.Genre.Trim(), normalizedGenre, StringComparison.OrdinalIgnoreCase))
                .OrderBy(s => s.Duration)
                .ThenBy(s => s.Title)
                .ToList();

            if (!matchingSongs.Any())
            {
                return (null, $"No songs found for genre '{normalizedGenre}'.");
            }

            var selectedSongs = new List<Song>();
            var accumulatedDuration = 0;

            foreach (var song in matchingSongs)
            {
                if (selectedSongs.Count >= options.MaxSongsPerPlaylist) break;
                if (accumulatedDuration + song.Duration <= dto.MaxDurationSeconds)
                {
                    selectedSongs.Add(song);
                    accumulatedDuration += song.Duration;
                }
            }

            if (!selectedSongs.Any())
            {
                return (null, $"No songs in genre '{normalizedGenre}' fit within the {dto.MaxDurationSeconds}s limit.");
            }

            var playlist = new Playlist
            {
                Name = normalizedName,
                Description = $"Auto-generated {normalizedGenre} playlist (limit: {dto.MaxDurationSeconds}s)",
                IsLocked = false,
                CreatedAt = DateTime.UtcNow,
                PlaylistSongs = selectedSongs.Select(s => new PlaylistSong
                {
                    SongId = s.Id,
                    Song = s,
                    AddedAt = DateTime.UtcNow
                }).ToList()
            };

            _playlistRepository.Add(playlist);
            _cache.Remove(AllPlaylistsCacheKey);

            return (_mapper.Map<PlaylistResponseDto>(playlist), null);
        }
    }
}