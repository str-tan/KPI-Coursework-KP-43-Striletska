using Microsoft.AspNetCore.Mvc;
using TuneBox.DTOs;
using TuneBox.Services;
using TuneBox.ViewModels;

namespace TuneBox.Controllers
{
    [Route("Songs")]
    public class SongsMvcController : Controller
    {
        private readonly SongService _songService;
        private readonly ArtistService _artistService;

        public SongsMvcController(SongService songService, ArtistService artistService)
        {
            _songService = songService;
            _artistService = artistService;
        }

        [HttpGet("")]
        public IActionResult Index(string? query, string? genre, int? artistId, int? minDuration, int? maxDuration)
        {
            var vm = new SongsIndexViewModel
            {
                Query = query,
                Genre = genre,
                ArtistId = artistId,
                MinDuration = minDuration,
                MaxDuration = maxDuration,
                Artists = _artistService.GetAllArtists().ToList()
            };

            try
            {
                bool hasFilter = !string.IsNullOrWhiteSpace(query) ||
                                 !string.IsNullOrWhiteSpace(genre) ||
                                 artistId.HasValue ||
                                 minDuration.HasValue ||
                                 maxDuration.HasValue;

                vm.Songs = hasFilter
                    ? _songService.SearchSongs(query, genre, artistId, minDuration, maxDuration).ToList()
                    : _songService.GetAllSongs().ToList();
            }
            catch (ArgumentException ex)
            {
                vm.SearchError = ex.Message;
                vm.Songs = new List<SongResponseDto>();
            }

            return View(vm);
        }

        [HttpGet("Create")]
        public IActionResult Create(int? artistId)
        {
            ViewBag.Artists = _artistService.GetAllArtists().ToList();
            return View(new SongCreateUpdateDto { ArtistId = artistId ?? 0 });
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public IActionResult Create(SongCreateUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Artists = _artistService.GetAllArtists().ToList();
                return View(dto);
            }

            var result = _songService.CreateSong(dto);
            if (result.ErrorMessage != null)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage);
                ViewBag.Artists = _artistService.GetAllArtists().ToList();
                return View(dto);
            }

            TempData["Success"] = $"Пісню \"{result.SongDto!.Title}\" (#{result.SongDto.Id}) створено.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Edit/{id:int}")]
        public IActionResult Edit(int id)
        {
            var song = _songService.GetSongById(id);
            if (song == null)
            {
                TempData["Error"] = $"Пісню #{id} не знайдено.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.SongId = id;
            ViewBag.Artists = _artistService.GetAllArtists().ToList();
            return View(new SongCreateUpdateDto
            {
                Title = song.Title,
                Duration = song.Duration,
                Genre = song.Genre,
                ArtistId = song.ArtistId
            });
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, SongCreateUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.SongId = id;
                ViewBag.Artists = _artistService.GetAllArtists().ToList();
                return View(dto);
            }

            var result = _songService.UpdateSong(id, dto);
            if (result.IsNotFound)
            {
                TempData["Error"] = $"Пісню #{id} не знайдено.";
                return RedirectToAction(nameof(Index));
            }

            if (result.ErrorMessage != null)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage);
                ViewBag.SongId = id;
                ViewBag.Artists = _artistService.GetAllArtists().ToList();
                return View(dto);
            }

            TempData["Success"] = $"Пісню #{id} успішно оновлено.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Delete/{id:int}")]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var deleted = _songService.DeleteSong(id);
            TempData[deleted ? "Success" : "Error"] = deleted
                ? $"Пісню #{id} видалено."
                : $"Пісню #{id} не знайдено.";

            return RedirectToAction(nameof(Index));
        }
    }
}