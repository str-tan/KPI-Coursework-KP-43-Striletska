namespace TuneBox.Models
{
    public class Playlist
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        // Захист плейлиста від редагування та видалення
        public bool IsLocked { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Навігаційна колекція треків у плейлисті
        public List<PlaylistSong> PlaylistSongs { get; set; } = new List<PlaylistSong>();
    }
}