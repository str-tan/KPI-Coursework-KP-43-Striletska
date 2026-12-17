using Microsoft.EntityFrameworkCore;
using TuneBox.Models;
using TuneBox.Repositories.Interfaces;

namespace TuneBox.Repositories
{
    public class PlaylistRepository : IPlaylistRepository
    {
        private readonly TuneBoxDbContext _context;
        private readonly ILogger<PlaylistRepository> _logger;

        public PlaylistRepository(TuneBoxDbContext context, ILogger<PlaylistRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        public IEnumerable<Playlist> GetAll()
        {
            _logger.LogInformation("DB: Fetching all playlists");
            return _context.Playlists
                .Include(p => p.PlaylistSongs)
                    .ThenInclude(ps => ps.Song)
                        .ThenInclude(s => s!.Artist)
                .ToList();
        }

        public Playlist? GetById(int id)
        {
            _logger.LogInformation("DB: Fetching playlist with ID {PlaylistId}", id);
            var playlist = _context.Playlists
                .Include(p => p.PlaylistSongs)
                    .ThenInclude(ps => ps.Song)
                        .ThenInclude(s => s!.Artist)
                .FirstOrDefault(p => p.Id == id);

            if (playlist == null)
            {
                _logger.LogWarning("DB: Playlist with ID {PlaylistId} was not found", id);
            }

            return playlist;
        }

        public void Add(Playlist playlist)
        {
            _context.Playlists.Add(playlist);
            _context.SaveChanges();
            _logger.LogInformation("Playlist {PlaylistId} ({PlaylistName}) created successfully", playlist.Id, playlist.Name);
        }

        public void Update(Playlist playlist)
        {
            _context.Playlists.Update(playlist);
            _context.SaveChanges();
            _logger.LogInformation("Playlist {PlaylistId} updated successfully", playlist.Id);
        }

        public void Delete(Playlist playlist)
        {
            _context.Playlists.Remove(playlist);
            _context.SaveChanges();
            _logger.LogInformation("Playlist {PlaylistId} deleted successfully", playlist.Id);
        }

        public void AddSong(PlaylistSong playlistSong)
        {
            _context.PlaylistSongs.Add(playlistSong);
            _context.SaveChanges();
            _logger.LogInformation("Song {SongId} added to playlist {PlaylistId}", playlistSong.SongId, playlistSong.PlaylistId);
        }

        public void RemoveSong(PlaylistSong playlistSong)
        {
            _context.PlaylistSongs.Remove(playlistSong);
            _context.SaveChanges();
            _logger.LogInformation("Song {SongId} removed from playlist {PlaylistId}", playlistSong.SongId, playlistSong.PlaylistId);
        }
    }
}