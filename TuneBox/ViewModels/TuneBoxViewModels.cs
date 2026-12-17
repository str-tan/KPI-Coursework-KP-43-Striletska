using TuneBox.DTOs;

namespace TuneBox.ViewModels
{
    public class DashboardViewModel
    {
        public int ArtistsCount { get; set; }
        public int SongsCount { get; set; }
        public int PlaylistsCount { get; set; }
        public int TotalDurationSeconds { get; set; }
        public List<(string Genre, int Count)> TopGenres { get; set; } = new();
        public List<PlaylistResponseDto> RecentPlaylists { get; set; } = new();
    }

    public class ArtistDetailsViewModel
    {
        public ArtistStatisticsDto Statistics { get; set; } = new();
        public List<SongResponseDto> Songs { get; set; } = new();
    }

    public class SongsIndexViewModel
    {
        public string? Query { get; set; }
        public string? Genre { get; set; }
        public int? ArtistId { get; set; }
        public int? MinDuration { get; set; }
        public int? MaxDuration { get; set; }
        public string? SearchError { get; set; }
        public List<SongResponseDto> Songs { get; set; } = new();
        public List<ArtistResponseDto> Artists { get; set; } = new();
    }

    public class PlaylistDetailsViewModel
    {
        public PlaylistResponseDto Playlist { get; set; } = new();
        public List<SongResponseDto> AvailableSongs { get; set; } = new();
        public int MaxSongsPerPlaylist { get; set; }
        public int MaxPlaylistDurationSeconds { get; set; }
    }
}