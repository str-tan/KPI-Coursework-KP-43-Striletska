using Microsoft.AspNetCore.Mvc;
using TuneBox.DTOs;
using TuneBox.Services;

namespace TuneBox.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PlaylistsController : ControllerBase
    {
        private readonly PlaylistService _playlistService;

        public PlaylistsController(PlaylistService playlistService)
        {
            _playlistService = playlistService;
        }

        // GET: api/playlists
        [HttpGet]
        public ActionResult<IEnumerable<PlaylistResponseDto>> GetAllPlaylists()
        {
            return Ok(_playlistService.GetAllPlaylists());
        }

        // GET: api/playlists/{id}
        [HttpGet("{id}")]
        public ActionResult<PlaylistResponseDto> GetPlaylistById(int id)
        {
            var playlist = _playlistService.GetPlaylistById(id);
            if (playlist == null)
            {
                return NotFound($"Playlist with ID {id} not found.");
            }

            return Ok(playlist);
        }

        // POST: api/playlists
        [HttpPost]
        public ActionResult<PlaylistResponseDto> CreatePlaylist([FromBody] PlaylistCreateUpdateDto dto)
        {
            var result = _playlistService.CreatePlaylist(dto);
            if (result.ErrorMessage != null)
            {
                return BadRequest(result.ErrorMessage);
            }

            return CreatedAtAction(nameof(GetPlaylistById), new { id = result.PlaylistDto!.Id }, result.PlaylistDto);
        }

        // PUT: api/playlists/{id}
        [HttpPut("{id}")]
        public IActionResult UpdatePlaylist(int id, [FromBody] PlaylistCreateUpdateDto dto)
        {
            var result = _playlistService.UpdatePlaylist(id, dto);
            if (result.IsNotFound) return NotFound($"Playlist with ID {id} not found.");
            if (result.ErrorMessage != null) return BadRequest(result.ErrorMessage);

            return NoContent();
        }

        // PATCH: api/playlists/{id}/toggle-lock
        [HttpPatch("{id}/toggle-lock")]
        public ActionResult<PlaylistResponseDto> ToggleLock(int id)
        {
            var updated = _playlistService.ToggleLock(id);
            if (updated == null) return NotFound($"Playlist with ID {id} not found.");

            return Ok(updated);
        }

        // DELETE: api/playlists/{id}
        [HttpDelete("{id}")]
        public IActionResult DeletePlaylist(int id)
        {
            var result = _playlistService.DeletePlaylist(id);
            if (result.IsNotFound) return NotFound($"Playlist with ID {id} not found.");
            if (result.ErrorMessage != null) return BadRequest(result.ErrorMessage);

            return NoContent();
        }

        // POST: api/playlists/{playlistId}/songs/{songId}
        [HttpPost("{playlistId}/songs/{songId}")]
        public IActionResult AddSongToPlaylist(int playlistId, int songId)
        {
            var result = _playlistService.AddSongToPlaylist(playlistId, songId);
            if (result.IsNotFound) return NotFound(result.ErrorMessage);
            if (result.ErrorMessage != null) return BadRequest(result.ErrorMessage);

            return NoContent();
        }

        // DELETE: api/playlists/{playlistId}/songs/{songId}
        [HttpDelete("{playlistId}/songs/{songId}")]
        public IActionResult RemoveSongFromPlaylist(int playlistId, int songId)
        {
            var result = _playlistService.RemoveSongFromPlaylist(playlistId, songId);
            if (result.IsNotFound) return NotFound(result.ErrorMessage);
            if (result.ErrorMessage != null) return BadRequest(result.ErrorMessage);

            return NoContent();
        }

        // POST: api/playlists/generate
        [HttpPost("generate")]
        public ActionResult<PlaylistResponseDto> GeneratePlaylist([FromBody] GeneratePlaylistDto dto)
        {
            try
            {
                var result = _playlistService.GeneratePlaylistByGenre(dto);
                if (result.ErrorMessage != null)
                {
                    return BadRequest(result.ErrorMessage);
                }

                return CreatedAtAction(nameof(GetPlaylistById), new { id = result.PlaylistDto!.Id }, result.PlaylistDto);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}