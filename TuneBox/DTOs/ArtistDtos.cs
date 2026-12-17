namespace TuneBox.DTOs
{
    // Використовується при GET-запитах
    public class ArtistResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
    }

    // Використовується при POST/PUT-запитах
    public class ArtistCreateUpdateDto
    {
        public string Name { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
    }

    // Аналітика по виконавцю
    public class ArtistStatisticsDto
    {
        public int ArtistId { get; set; }
        public string ArtistName { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public int SongsCount { get; set; }
        public int MaxSongsLimit { get; set; }
        public double LimitUsagePercent { get; set; }
        public int TotalDurationSeconds { get; set; }
        public double AverageDurationSeconds { get; set; }
        public string TopGenre { get; set; } = "N/A";
    }
}