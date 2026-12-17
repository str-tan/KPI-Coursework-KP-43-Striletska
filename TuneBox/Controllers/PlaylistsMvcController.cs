using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TuneBox.DTOs;
using TuneBox.Options;
using TuneBox.Services;
using TuneBox.ViewModels;

namespace TuneBox.Controllers
{
    [Route("Playlists")]
    public class PlaylistsMvcController : Controller
    {
        private readonly PlaylistService _playlistService;
        private readonly SongService _songService;
        private readonly IOptionsMonitor<TuneBoxOptions> _optionsMonitor;

        public PlaylistsMvcController(
            PlaylistService playlistService,
            SongService songService,
            IOptionsMonitor<TuneBoxOptions> optionsMonitor)
        {
            _playlistService = playlistService;
            _songService = songService;
            _optionsMonitor = optionsMonitor;
        }

        [HttpGet("")]
        public IActionResult Index()
        {
            var playlists = _playlistService.GetAllPlaylists().ToList();
            return View(playlists);
        }

        [HttpGet("Details/{id:int}")]
        public IActionResult Details(int id)
        {
            var playlist = _playlistService.GetPlaylistById(id);
            if (playlist == null)
            {
                TempData["Error"] = $"Плейлист #{id} не знайдено.";
                return RedirectToAction(nameof(Index));
            }

            var options = _optionsMonitor.CurrentValue;
            var vm = new PlaylistDetailsViewModel
            {
                Playlist = playlist,
                AvailableSongs = _songService.GetAllSongs().ToList(),
                MaxSongsPerPlaylist = options.MaxSongsPerPlaylist,
                MaxPlaylistDurationSeconds = options.MaxPlaylistDurationSeconds
            };

            return View(vm);
        }

        [HttpGet("Create")]
        public IActionResult Create()
        {
            return View(new PlaylistCreateUpdateDto());
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public IActionResult Create(PlaylistCreateUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                return View(dto);
            }

            var result = _playlistService.CreatePlaylist(dto);
            if (result.ErrorMessage != null)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage);
                return View(dto);
            }

            TempData["Success"] = $"Плейлист \"{result.PlaylistDto!.Name}\" створено.";
            return RedirectToAction(nameof(Details), new { id = result.PlaylistDto.Id });
        }

        [HttpGet("Edit/{id:int}")]
        public IActionResult Edit(int id)
        {
            var playlist = _playlistService.GetPlaylistById(id);
            if (playlist == null)
            {
                TempData["Error"] = $"Плейлист #{id} не знайдено.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.PlaylistId = id;
            return View(new PlaylistCreateUpdateDto
            {
                Name = playlist.Name,
                Description = playlist.Description,
                IsLocked = playlist.IsLocked
            });
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, PlaylistCreateUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.PlaylistId = id;
                return View(dto);
            }

            var result = _playlistService.UpdatePlaylist(id, dto);
            if (result.IsNotFound)
            {
                TempData["Error"] = $"Плейлист #{id} не знайдено.";
                return RedirectToAction(nameof(Index));
            }

            if (result.ErrorMessage != null)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage);
                ViewBag.PlaylistId = id;
                return View(dto);
            }

            TempData["Success"] = $"Плейлист #{id} оновлено.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost("ToggleLock/{id:int}")]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleLock(int id)
        {
            var updated = _playlistService.ToggleLock(id);
            if (updated == null)
            {
                TempData["Error"] = $"Плейлист #{id} не знайдено.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = updated.IsLocked
                ? $"Плейлист \"{updated.Name}\" заблоковано."
                : $"Плейлист \"{updated.Name}\" розблоковано.";

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost("Delete/{id:int}")]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var result = _playlistService.DeletePlaylist(id);
            if (result.IsNotFound)
            {
                TempData["Error"] = $"Плейлист #{id} не знайдено.";
            }
            else if (result.ErrorMessage != null)
            {
                TempData["Error"] = result.ErrorMessage;
            }
            else
            {
                TempData["Success"] = $"Плейлист #{id} видалено.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost("AddSong")]
        [ValidateAntiForgeryToken]
        public IActionResult AddSong(int playlistId, int songId)
        {
            var result = _playlistService.AddSongToPlaylist(playlistId, songId);
            if (result.ErrorMessage != null)
            {
                TempData["Error"] = result.ErrorMessage;
            }
            else
            {
                TempData["Success"] = "Пісню додано до плейлиста.";
            }

            return RedirectToAction(nameof(Details), new { id = playlistId });
        }

        [HttpPost("RemoveSong")]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveSong(int playlistId, int songId)
        {
            var result = _playlistService.RemoveSongFromPlaylist(playlistId, songId);
            if (result.ErrorMessage != null)
            {
                TempData["Error"] = result.ErrorMessage;
            }
            else
            {
                TempData["Success"] = "Пісню видалено з плейлиста.";
            }

            return RedirectToAction(nameof(Details), new { id = playlistId });
        }

        [HttpGet("Generate")]
        public IActionResult Generate()
        {
            return View(new GeneratePlaylistDto { MaxDurationSeconds = 600 });
        }

        [HttpPost("Generate")]
        [ValidateAntiForgeryToken]
        public IActionResult Generate(GeneratePlaylistDto dto)
        {
            if (!ModelState.IsValid)
            {
                return View(dto);
            }

            try
            {
                var result = _playlistService.GeneratePlaylistByGenre(dto);
                if (result.ErrorMessage != null)
                {
                    ModelState.AddModelError(string.Empty, result.ErrorMessage);
                    return View(dto);
                }

                TempData["Success"] = $"Плейлист \"{result.PlaylistDto!.Name}\" автоматично згенеровано ({result.PlaylistDto.SongsCount} треків).";
                return RedirectToAction(nameof(Details), new { id = result.PlaylistDto.Id });
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(dto);
            }
        }
    }
}