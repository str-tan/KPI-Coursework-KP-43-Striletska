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
    public class SongServiceTests
    {
        private readonly Mock<ISongRepository> _songRepoMock;
        private readonly Mock<IArtistRepository> _artistRepoMock;
        private readonly IMapper _mapper;
        private readonly IMemoryCache _cache;
        private readonly Mock<IOptionsMonitor<TuneBoxOptions>> _optionsMock;
        private readonly Mock<ILogger<SongService>> _loggerMock;
        private readonly SongService _service;

        public SongServiceTests()
        {
            _songRepoMock = new Mock<ISongRepository>();
            _artistRepoMock = new Mock<IArtistRepository>();
            _mapper = TestHelpers.CreateMapper();
            _cache = TestHelpers.CreateMemoryCache();
            _optionsMock = TestHelpers.CreateOptionsMock();
            _loggerMock = new Mock<ILogger<SongService>>();

            _service = new SongService(
                _songRepoMock.Object,
                _artistRepoMock.Object,
                _mapper,
                _cache,
                _optionsMock.Object,
                _loggerMock.Object);
        }

        [Theory]
        [InlineData(10)]  // нижня межа (MinSongDurationSeconds)
        [InlineData(240)] // типове значення
        [InlineData(600)] // верхня межа (MaxSongDurationSeconds)
        public void CreateSong_ValidAndBoundaryDuration_Succeeds(int duration)
        {
            // Arrange
            _artistRepoMock.Setup(r => r.Exists(1)).Returns(true);
            _songRepoMock.Setup(r => r.GetByArtistId(1)).Returns(new List<Song>());

            var dto = new SongCreateUpdateDto
            {
                Title = "  Boundary Track  ",
                Duration = duration,
                Genre = "  Indie Rock  ",
                ArtistId = 1
            };

            // Act
            var (songDto, error) = _service.CreateSong(dto);

            // Assert
            Assert.NotNull(songDto);
            Assert.Null(error);
            Assert.Equal("Boundary Track", songDto.Title);
            Assert.Equal(duration, songDto.Duration);
            _songRepoMock.Verify(
                r => r.Add(It.Is<Song>(s => s.Title == "Boundary Track" && s.Genre == "Indie Rock")),
                Times.Once);
        }

        [Theory]
        [InlineData(-5)]
        [InlineData(0)]
        [InlineData(9)]   // на 1 нижче межі (Min = 10)
        [InlineData(601)] // на 1 вище межі (Max = 600)
        public void CreateSong_OutOfBoundsDuration_ReturnsErrorAndNeverAdds(int duration)
        {
            // Arrange
            _artistRepoMock.Setup(r => r.Exists(1)).Returns(true);
            var dto = new SongCreateUpdateDto
            {
                Title = "Invalid Duration",
                Duration = duration,
                Genre = "Pop",
                ArtistId = 1
            };

            // Act
            var (songDto, error) = _service.CreateSong(dto);

            // Assert
            Assert.Null(songDto);
            Assert.NotNull(error);
            _songRepoMock.Verify(r => r.Add(It.IsAny<Song>()), Times.Never);
        }

        [Fact]
        public void CreateSong_WhenArtistHasFourSongs_BoundaryAllowsFifthSong()
        {
            // Arrange (ліміт = 5, зараз 4 пісні — рівно перед межею)
            _artistRepoMock.Setup(r => r.Exists(1)).Returns(true);
            _songRepoMock.Setup(r => r.GetByArtistId(1)).Returns(new List<Song>
            {
                new() { Id = 1, Title = "Song 1", Duration = 180, Genre = "Rock", ArtistId = 1 },
                new() { Id = 2, Title = "Song 2", Duration = 190, Genre = "Rock", ArtistId = 1 },
                new() { Id = 3, Title = "Song 3", Duration = 200, Genre = "Rock", ArtistId = 1 },
                new() { Id = 4, Title = "Song 4", Duration = 210, Genre = "Rock", ArtistId = 1 }
            });

            var dto = new SongCreateUpdateDto { Title = "Song 5", Duration = 220, Genre = "Rock", ArtistId = 1 };

            // Act
            var (songDto, error) = _service.CreateSong(dto);

            // Assert
            Assert.NotNull(songDto);
            Assert.Null(error);
            _songRepoMock.Verify(r => r.Add(It.IsAny<Song>()), Times.Once);
        }

        [Fact]
        public void CreateSong_WhenArtistReachedMaxSongsLimit_ReturnsError()
        {
            // Arrange (ліміт = 5, вже є 5 пісень)
            _artistRepoMock.Setup(r => r.Exists(1)).Returns(true);
            _songRepoMock.Setup(r => r.GetByArtistId(1)).Returns(new List<Song>
            {
                new() { Id = 1, Title = "S1", ArtistId = 1 },
                new() { Id = 2, Title = "S2", ArtistId = 1 },
                new() { Id = 3, Title = "S3", ArtistId = 1 },
                new() { Id = 4, Title = "S4", ArtistId = 1 },
                new() { Id = 5, Title = "S5", ArtistId = 1 }
            });

            var dto = new SongCreateUpdateDto { Title = "S6", Duration = 200, Genre = "Rock", ArtistId = 1 };

            // Act
            var (songDto, error) = _service.CreateSong(dto);

            // Assert
            Assert.Null(songDto);
            Assert.Contains("maximum allowed number of songs (5)", error);
            _songRepoMock.Verify(r => r.Add(It.IsAny<Song>()), Times.Never);
        }

        [Fact]
        public void CreateSong_DuplicateTitleForSameArtist_CaseInsensitive_ReturnsError()
        {
            // Arrange
            _artistRepoMock.Setup(r => r.Exists(1)).Returns(true);
            _songRepoMock.Setup(r => r.GetByArtistId(1)).Returns(new List<Song>
            {
                new() { Id = 1, Title = "Good Grief", Duration = 215, Genre = "Indie Rock", ArtistId = 1 }
            });

            var dto = new SongCreateUpdateDto { Title = "  good grief ", Duration = 215, Genre = "Indie Rock", ArtistId = 1 };

            // Act
            var (songDto, error) = _service.CreateSong(dto);

            // Assert
            Assert.Null(songDto);
            Assert.Contains("already has a song titled", error);
            _songRepoMock.Verify(r => r.Add(It.IsAny<Song>()), Times.Never);
        }

        [Fact]
        public void UpdateSong_MovingToArtistAtLimit_ReturnsError()
        {
            // Arrange
            var existing = new Song { Id = 10, Title = "Track", Duration = 200, Genre = "Pop", ArtistId = 1 };
            _songRepoMock.Setup(r => r.GetById(10)).Returns(existing);
            _artistRepoMock.Setup(r => r.Exists(2)).Returns(true);
            _songRepoMock.Setup(r => r.GetByArtistId(2)).Returns(new List<Song>
            {
                new() { Id = 1, Title = "A" }, new() { Id = 2, Title = "B" },
                new() { Id = 3, Title = "C" }, new() { Id = 4, Title = "D" },
                new() { Id = 5, Title = "E" }
            });

            var dto = new SongCreateUpdateDto { Title = "Track", Duration = 200, Genre = "Pop", ArtistId = 2 };

            // Act
            var result = _service.UpdateSong(10, dto);

            // Assert
            Assert.False(result.IsSuccess);
            Assert.False(result.IsNotFound);
            Assert.Contains("maximum allowed number of songs", result.ErrorMessage);
            _songRepoMock.Verify(r => r.Update(It.IsAny<Song>()), Times.Never);
        }

        [Fact]
        public void DeleteSong_NonExistingId_ReturnsFalse()
        {
            // Arrange
            _songRepoMock.Setup(r => r.GetById(999)).Returns((Song?)null);

            // Act
            var deleted = _service.DeleteSong(999);

            // Assert
            Assert.False(deleted);
            _songRepoMock.Verify(r => r.Delete(It.IsAny<Song>()), Times.Never);
        }

        [Fact]
        public void SearchSongs_WithGenreAndDurationRange_ReturnsMatchingSongs()
        {
            // Arrange
            _songRepoMock.Setup(r => r.GetAll()).Returns(new List<Song>
            {
                new() { Id = 1, Title = "Good Grief", Duration = 215, Genre = "Indie Rock", ArtistId = 1 },
                new() { Id = 2, Title = "Short Interlude", Duration = 60, Genre = "Indie Rock", ArtistId = 1 },
                new() { Id = 3, Title = "Pop Hit", Duration = 210, Genre = "Pop", ArtistId = 2 }
            });

            // Act
            var result = _service.SearchSongs(genre: "indie rock", minDuration: 150, maxDuration: 300).ToList();

            // Assert
            Assert.NotEmpty(result);
            Assert.Single(result);
            Assert.Contains(result, s => s.Title == "Good Grief");
        }

        [Fact]
        public void SearchSongs_NonMatchingGenre_ReturnsEmptyCollection()
        {
            // Arrange
            _songRepoMock.Setup(r => r.GetAll()).Returns(new List<Song>
            {
                new() { Id = 1, Title = "Good Grief", Duration = 215, Genre = "Indie Rock", ArtistId = 1 }
            });

            // Act
            var result = _service.SearchSongs(genre: "Jazz").ToList();

            // Assert
            Assert.Empty(result);
        }

        [Fact]
        public void SearchSongs_MinDurationGreaterThanMaxDuration_ThrowsArgumentException()
        {
            // Arrange & Act & Assert
            Assert.Throws<ArgumentException>(() =>
                _service.SearchSongs(minDuration: 300, maxDuration: 100));
        }
    }
}
