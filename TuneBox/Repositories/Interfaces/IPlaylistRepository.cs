using TuneBox.Models;

namespace TuneBox.Repositories.Interfaces
{
    public interface IPlaylistRepository
    {
        IEnumerable<Playlist> GetAll();
        Playlist? GetById(int id);
        void Add(Playlist playlist);
        void Update(Playlist playlist);
        void Delete(Playlist playlist);
        void AddSong(PlaylistSong playlistSong);
        void RemoveSong(PlaylistSong playlistSong);
    }
}