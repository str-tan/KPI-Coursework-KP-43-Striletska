using AutoMapper;
using TuneBox.DTOs;
using TuneBox.Models;

namespace TuneBox.Profiles
{
    public class TuneBoxProfile : Profile
    {
        public TuneBoxProfile()
        {
            // Мапінг для Artist
            CreateMap<Artist, ArtistResponseDto>();
            CreateMap<ArtistCreateUpdateDto, Artist>();

            // Мапінг для Song
            CreateMap<Song, SongResponseDto>()
                .ForMember(dest => dest.ArtistName, opt => opt.MapFrom(src => src.Artist != null ? src.Artist.Name : string.Empty));
            CreateMap<SongCreateUpdateDto, Song>();

            // Мапінг для Playlist
            CreateMap<Playlist, PlaylistResponseDto>()
                .ForMember(dest => dest.Songs, opt => opt.MapFrom(src =>
                    src.PlaylistSongs
                        .Where(ps => ps.Song != null)
                        .Select(ps => ps.Song!)))
                .ForMember(dest => dest.SongsCount, opt => opt.MapFrom(src => src.PlaylistSongs.Count))
                .ForMember(dest => dest.TotalDurationSeconds, opt => opt.MapFrom(src =>
                    src.PlaylistSongs
                        .Where(ps => ps.Song != null)
                        .Sum(ps => ps.Song!.Duration)));

            CreateMap<PlaylistCreateUpdateDto, Playlist>();
        }
    }
}