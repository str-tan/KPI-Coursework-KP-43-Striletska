namespace TuneBox.DTOs
{
    // Використовується при GET-запитах
    public class PlaylistResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsLocked { get; set; }
        public DateTime CreatedAt { get; set; }
        public int SongsCount { get; set; }
        public int TotalDurationSeconds { get; set; }
        public List<SongResponseDto> Songs { get; set; } = new List<SongResponseDto>();
    }

    // Використовується при POST/PUT-запитах
    public class PlaylistCreateUpdateDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsLocked { get; set; }
    }

    // Використовується для автогенерації плейлиста за жанром і лімітом часу
    public class GeneratePlaylistDto
    {
        public string Name { get; set; } = string.Empty;
        public string Genre { get; set; } = string.Empty;
        public int MaxDurationSeconds { get; set; } = 600;
    }
}