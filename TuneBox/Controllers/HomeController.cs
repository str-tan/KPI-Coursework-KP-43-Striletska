using Microsoft.AspNetCore.Mvc;
using TuneBox.Services;
using TuneBox.ViewModels;

namespace TuneBox.Controllers
{
    public class HomeController : Controller
    {
        private readonly ArtistService _artistService;
        private readonly SongService _songService;
        private readonly PlaylistService _playlistService;

        public HomeController(
            ArtistService artistService,
            SongService songService,
            PlaylistService playlistService)
        {
            _artistService = artistService;
            _songService = songService;
            _playlistService = playlistService;
        }

        public IActionResult Index()
        {
            var artists = _artistService.GetAllArtists().ToList();
            var songs = _songService.GetAllSongs().ToList();
            var playlists = _playlistService.GetAllPlaylists().ToList();

            var topGenres = songs
                .GroupBy(s => s.Genre.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g => (Genre: g.Key, Count: g.Count()))
                .OrderByDescending(x => x.Count)
                .Take(5)
                .ToList();

            var vm = new DashboardViewModel
            {
                ArtistsCount = artists.Count,
                SongsCount = songs.Count,
                PlaylistsCount = playlists.Count,
                TotalDurationSeconds = songs.Sum(s => s.Duration),
                TopGenres = topGenres,
                RecentPlaylists = playlists.OrderByDescending(p => p.CreatedAt).Take(4).ToList()
            };

            return View(vm);
        }
    }
}