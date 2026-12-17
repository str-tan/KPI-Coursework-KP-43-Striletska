using AutoMapper;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using TuneBox.DTOs;
using TuneBox.Models;
using TuneBox.Options;
using TuneBox.Repositories.Interfaces;
using TuneBox.Services;

namespace TuneBox.UnitTests
{
    public class PlaylistServiceTests
    {
        private readonly Mock<IPlaylistRepository> _playlistRepoMock;
        private readonly Mock<ISongRepository> _songRepoMock;
        private readonly IMapper _mapper;
        private readonly IMemoryCache _cache;
        private readonly Mock<IOptionsMonitor<TuneBoxOptions>> _optionsMock;
        private readonly Mock<ILogger<PlaylistService>> _loggerMock;
        private readonly PlaylistService _service;

        public PlaylistServiceTests()
        {
            _playlistRepoMock = new Mock<IPlaylistRepository>();
            _songRepoMock = new Mock<ISongRepository>();
            _mapper = TestHelpers.CreateMapper();
            _cache = TestHelpers.CreateMemoryCache();
            _optionsMock = TestHelpers.CreateOptionsMock();
            _loggerMock = new Mock<ILogger<PlaylistService>>();

            _service = new PlaylistService(
                _playlistRepoMock.Object,
                _songRepoMock.Object,
                _mapper,
                _cache,
                _optionsMock.Object,
                _loggerMock.Object);
        }

        [Fact]
        public void CreatePlaylist_UniqueName_Succeeds()
        {
            // Arrange
            _playlistRepoMock.Setup(r => r.GetAll()).Returns(new List<Playlist>());
            var dto = new PlaylistCreateUpdateDto { Name = "  Chill Vibes  ", Description = "Evening mix" };

            // Act
            var (playlistDto, error) = _service.CreatePlaylist(dto);

            // Assert
            Assert.NotNull(playlistDto);
            Assert.Null(error);
            Assert.Equal("Chill Vibes", playlistDto.Name);
            _playlistRepoMock.Verify(r => r.Add(It.Is<Playlist>(p => p.Name == "Chill Vibes")), Times.Once);
        }

        [Fact]
        public void CreatePlaylist_DuplicateName_ReturnsError()
        {
            // Arrange
            _playlistRepoMock.Setup(r => r.GetAll()).Returns(new List<Playlist>
            {
                new() { Id = 1, Name = "Chill Vibes" }
            });

            // Act
            var (playlistDto, error) = _service.CreatePlaylist(new PlaylistCreateUpdateDto { Name = "chill vibes" });

            // Assert
            Assert.Null(playlistDto);
            Assert.Contains("already exists", error);
            _playlistRepoMock.Verify(r => r.Add(It.IsAny<Playlist>()), Times.Never);
        }

        [Fact]
        public void AddSongToPlaylist_ExactBoundaryDuration1800Seconds_Succeeds()
        {
            // Arrange (поточна тривалість 1500с + нова пісня 300с = рівно 1800с)
            var playlist = new Playlist
            {
                Id = 1,
                Name = "Workout",
                IsLocked = false,
                PlaylistSongs = new List<PlaylistSong>
                {
                    new() { PlaylistId = 1, SongId = 1, Song = new Song { Id = 1, Duration = 500 } },
                    new() { PlaylistId = 1, SongId = 2, Song = new Song { Id = 2, Duration = 500 } },
                    new() { PlaylistId = 1, SongId = 3, Song = new Song { Id = 3, Duration = 500 } }
                }
            };
            var newSong = new Song { Id = 4, Title = "Final Track", Duration = 300 };

            _playlistRepoMock.Setup(r => r.GetById(1)).Returns(playlist);
            _songRepoMock.Setup(r => r.GetById(4)).Returns(newSong);

            // Act
            var result = _service.AddSongToPlaylist(1, 4);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Null(result.ErrorMessage);
            _playlistRepoMock.Verify(r => r.AddSong(It.Is<PlaylistSong>(ps => ps.PlaylistId == 1 && ps.SongId == 4)), Times.Once);
        }

        [Fact]
        public void AddSongToPlaylist_ExceedsMaxDuration1801Seconds_ReturnsError()
        {
            // Arrange (1500с + 301с = 1801с > 1800с)
            var playlist = new Playlist
            {
                Id = 1,
                Name = "Workout",
                IsLocked = false,
                PlaylistSongs = new List<PlaylistSong>
                {
                    new() { PlaylistId = 1, SongId = 1, Song = new Song { Id = 1, Duration = 1500 } }
                }
            };
            var newSong = new Song { Id = 2, Title = "Too Long", Duration = 301 };

            _playlistRepoMock.Setup(r => r.GetById(1)).Returns(playlist);
            _songRepoMock.Setup(r => r.GetById(2)).Returns(newSong);

            // Act
            var result = _service.AddSongToPlaylist(1, 2);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("maximum playlist duration", result.ErrorMessage);
            _playlistRepoMock.Verify(r => r.AddSong(It.IsAny<PlaylistSong>()), Times.Never);
        }

        [Fact]
        public void AddSongToPlaylist_DuplicateSong_ReturnsError()
        {
            // Arrange
            var playlist = new Playlist
            {
                Id = 1,
                Name = "Favorites",
                PlaylistSongs = new List<PlaylistSong>
                {
                    new() { PlaylistId = 1, SongId = 5, Song = new Song { Id = 5, Title = "505", Duration = 250 } }
                }
            };
            _playlistRepoMock.Setup(r => r.GetById(1)).Returns(playlist);
            _songRepoMock.Setup(r => r.GetById(5)).Returns(new Song { Id = 5, Title = "505", Duration = 250 });

            // Act
            var result = _service.AddSongToPlaylist(1, 5);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("already in playlist", result.ErrorMessage);
            _playlistRepoMock.Verify(r => r.AddSong(It.IsAny<PlaylistSong>()), Times.Never);
        }

        [Fact]
        public void AddSongToPlaylist_LockedPlaylist_ReturnsError()
        {
            // Arrange
            var playlist = new Playlist { Id = 1, Name = "Archived", IsLocked = true };
            _playlistRepoMock.Setup(r => r.GetById(1)).Returns(playlist);
            _songRepoMock.Setup(r => r.GetById(2)).Returns(new Song { Id = 2, Title = "Track", Duration = 180 });

            // Act
            var result = _service.AddSongToPlaylist(1, 2);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("locked playlist", result.ErrorMessage);
            _playlistRepoMock.Verify(r => r.AddSong(It.IsAny<PlaylistSong>()), Times.Never);
        }

        [Fact]
        public void ToggleLock_ExistingPlaylist_SwitchesLockState()
        {
            // Arrange
            var playlist = new Playlist { Id = 1, Name = "Roadtrip", IsLocked = false };
            var initialLock = playlist.IsLocked;
            _playlistRepoMock.Setup(r => r.GetById(1)).Returns(playlist);

            // Act
            var updated = _service.ToggleLock(1);

            // Assert
            Assert.NotNull(updated);
            Assert.NotEqual(initialLock, updated.IsLocked);
            Assert.True(updated.IsLocked);
            _playlistRepoMock.Verify(r => r.Update(playlist), Times.Once);
        }

        [Fact]
        public void DeletePlaylist_WhenLocked_ReturnsErrorAndNeverDeletes()
        {
            // Arrange
            var playlist = new Playlist { Id = 1, Name = "Protected", IsLocked = true };
            _playlistRepoMock.Setup(r => r.GetById(1)).Returns(playlist);

            // Act
            var result = _service.DeletePlaylist(1);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.Contains("Cannot delete a locked playlist", result.ErrorMessage);
            _playlistRepoMock.Verify(r => r.Delete(It.IsAny<Playlist>()), Times.Never);
        }

        [Fact]
        public void GeneratePlaylistByGenre_ValidParams_SelectsSongsWithinDurationLimit()
        {
            // Arrange
            _playlistRepoMock.Setup(r => r.GetAll()).Returns(new List<Playlist>());
            _songRepoMock.Setup(r => r.GetAll()).Returns(new List<Song>
            {
                new() { Id = 1, Title = "Short Indie", Duration = 150, Genre = "Indie Rock" },
                new() { Id = 2, Title = "Medium Indie", Duration = 200, Genre = "Indie Rock" },
                new() { Id = 3, Title = "Long Indie", Duration = 400, Genre = "Indie Rock" },
                new() { Id = 4, Title = "Pop Song", Duration = 120, Genre = "Pop" }
            });

            var dto = new GeneratePlaylistDto
            {
                Name = "Indie Auto Mix",
                Genre = "indie rock",
                MaxDurationSeconds = 400
            };

            // Act
            var (playlistDto, error) = _service.GeneratePlaylistByGenre(dto);

            // Assert
            Assert.NotNull(playlistDto);
            Assert.Null(error);
            Assert.Equal(2, playlistDto.SongsCount); // 150 + 200 = 350 <= 400 (третя вже не влізе)
            Assert.Equal(350, playlistDto.TotalDurationSeconds);
            Assert.Contains(playlistDto.Songs, s => s.Title == "Short Indie");
            Assert.Contains(playlistDto.Songs, s => s.Title == "Medium Indie");
        }

        [Theory]
        [InlineData(29)]   // нижче межі MinAutoPlaylistDurationSeconds (30)
        [InlineData(1801)] // вище межі MaxPlaylistDurationSeconds (1800)
        public void GeneratePlaylistByGenre_InvalidMaxDuration_ThrowsArgumentException(int maxDuration)
        {
            // Arrange
            var dto = new GeneratePlaylistDto
            {
                Name = "Invalid Mix",
                Genre = "Rock",
                MaxDurationSeconds = maxDuration
            };

            // Act & Assert
            Assert.Throws<ArgumentException>(() => _service.GeneratePlaylistByGenre(dto));
        }
    }
}