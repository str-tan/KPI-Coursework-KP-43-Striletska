using Microsoft.AspNetCore.Mvc;
using TuneBox.DTOs;
using TuneBox.Services;
using TuneBox.ViewModels;

namespace TuneBox.Controllers
{
    [Route("Artists")]
    public class ArtistsMvcController : Controller
    {
        private readonly ArtistService _artistService;

        public ArtistsMvcController(ArtistService artistService)
        {
            _artistService = artistService;
        }

        [HttpGet("")]
        public IActionResult Index(string? search)
        {
            var artists = _artistService.GetAllArtists();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var q = search.Trim();
                artists = artists.Where(a =>
                    a.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    a.Country.Contains(q, StringComparison.OrdinalIgnoreCase));
            }

            ViewBag.Search = search;
            return View(artists.ToList());
        }

        [HttpGet("Details/{id:int}")]
        public IActionResult Details(int id)
        {
            var stats = _artistService.GetArtistStatistics(id);
            if (stats == null)
            {
                TempData["Error"] = $"Виконавця #{id} не знайдено.";
                return RedirectToAction(nameof(Index));
            }

            var songs = _artistService.GetSongsByArtist(id)?.ToList() ?? new List<SongResponseDto>();

            var vm = new ArtistDetailsViewModel
            {
                Statistics = stats,
                Songs = songs
            };

            return View(vm);
        }

        [HttpGet("Create")]
        public IActionResult Create()
        {
            return View(new ArtistCreateUpdateDto());
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public IActionResult Create(ArtistCreateUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                return View(dto);
            }

            var created = _artistService.CreateArtist(dto);
            TempData["Success"] = $"Виконавця \"{created.Name}\" (#{created.Id}) створено.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Edit/{id:int}")]
        public IActionResult Edit(int id)
        {
            var artist = _artistService.GetArtistById(id);
            if (artist == null)
            {
                TempData["Error"] = $"Виконавця #{id} не знайдено.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.ArtistId = id;
            return View(new ArtistCreateUpdateDto
            {
                Name = artist.Name,
                Country = artist.Country
            });
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, ArtistCreateUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.ArtistId = id;
                return View(dto);
            }

            var updated = _artistService.UpdateArtist(id, dto);
            if (!updated)
            {
                TempData["Error"] = $"Виконавця #{id} не знайдено.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = $"Виконавця #{id} успішно оновлено.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Delete/{id:int}")]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var deleted = _artistService.DeleteArtist(id);
            if (!deleted)
            {
                TempData["Error"] = $"Виконавця #{id} не знайдено.";
            }
            else
            {
                TempData["Success"] = $"Виконавця #{id} та його пісні видалено.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}