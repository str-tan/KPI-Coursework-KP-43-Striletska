namespace TuneBox.Options
{
    public class TuneBoxOptions
    {
        public const string SectionName = "TuneBox";

        public int MaxSongsPerArtist { get; set; } = 5;

        public int MinSongDurationSeconds { get; set; } = 10;

        public int MaxSongDurationSeconds { get; set; } = 600;

        public int MaxSongsPerPlaylist { get; set; } = 10;
       
        public int MaxPlaylistDurationSeconds { get; set; } = 1800;
  
        public int MinAutoPlaylistDurationSeconds { get; set; } = 30;

        public int CacheDurationSeconds { get; set; } = 60;
    }
}