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
    public class ArtistServiceTests
    {
        private readonly Mock<IArtistRepository> _artistRepoMock;
        private readonly Mock<ISongRepository> _songRepoMock;
        private readonly IMapper _mapper;
        private readonly IMemoryCache _cache;
        private readonly Mock<IOptionsMonitor<TuneBoxOptions>> _optionsMock;
        private readonly Mock<ILogger<ArtistService>> _loggerMock;
        private readonly ArtistService _service;

        public ArtistServiceTests()
        {
            _artistRepoMock = new Mock<IArtistRepository>();
            _songRepoMock = new Mock<ISongRepository>();
            _mapper = TestHelpers.CreateMapper();
            _cache = TestHelpers.CreateMemoryCache();
            _optionsMock = TestHelpers.CreateOptionsMock();
            _loggerMock = new Mock<ILogger<ArtistService>>();

            _service = new ArtistService(
                _artistRepoMock.Object,
                _songRepoMock.Object,
                _mapper,
                _cache,
                _optionsMock.Object,
                _loggerMock.Object);
        }

        [Fact]
        public void GetAllArtists_WhenArtistsExist_ReturnsNonEmptyList()
        {
            // Arrange
            var artists = new List<Artist>
            {
                new() { Id = 1, Name = "The Neighbourhood", Country = "USA" },
                new() { Id = 2, Name = "Radiohead", Country = "UK" }
            };
            _artistRepoMock.Setup(r => r.GetAll()).Returns(artists);

            // Act
            var result = _service.GetAllArtists().ToList();

            // Assert
            Assert.NotEmpty(result);
            Assert.Equal(2, result.Count);
            Assert.Contains(result, a => a.Name == "The Neighbourhood");
        }

        [Fact]
        public void CreateArtist_ValidDtoWithSpaces_TrimsFieldsAndCallsRepository()
        {
            // Arrange
            var dto = new ArtistCreateUpdateDto
            {
                Name = "  The 1975  ",
                Country = "  England  "
            };

            // Act
            var result = _service.CreateArtist(dto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("The 1975", result.Name);
            Assert.Equal("England", result.Country);
            _artistRepoMock.Verify(
                r => r.Add(It.Is<Artist>(a => a.Name == "The 1975" && a.Country == "England")),
                Times.Once);
        }

        [Fact]
        public void GetAllArtists_AfterCreateArtist_InvalidatesCacheAndCallsRepoExactlyTwice()
        {
            // Arrange
            _artistRepoMock.Setup(r => r.GetAll()).Returns(new List<Artist>
            {
                new() { Id = 1, Name = "Muse", Country = "UK" }
            });

            // Act
            _service.GetAllArtists(); // 1-й виклик (Cache MISS)
            _service.GetAllArtists(); // з кешу (Cache HIT)
            _service.CreateArtist(new ArtistCreateUpdateDto { Name = "Blur", Country = "UK" }); // інвалідація
            _service.GetAllArtists(); // 2-й виклик (Cache MISS)

            // Assert
            _artistRepoMock.Verify(r => r.GetAll(), Times.Exactly(2));
        }

        [Fact]
        public void UpdateArtist_ExistingArtist_UpdatesValuesAndReturnsTrue()
        {
            // Arrange
            var existing = new Artist { Id = 1, Name = "Old Name", Country = "USA" };
            var oldName = existing.Name;
            _artistRepoMock.Setup(r => r.GetById(1)).Returns(existing);

            var dto = new ArtistCreateUpdateDto { Name = "New Name", Country = "Canada" };

            // Act
            var isUpdated = _service.UpdateArtist(1, dto);

            // Assert
            Assert.True(isUpdated);
            Assert.NotEqual(oldName, existing.Name);
            Assert.Equal("New Name", existing.Name);
            _artistRepoMock.Verify(r => r.Update(It.IsAny<Artist>()));
        }

        [Fact]
        public void UpdateArtist_NonExistingId_ReturnsFalseAndNeverUpdates()
        {
            // Arrange
            _artistRepoMock.Setup(r => r.GetById(999)).Returns((Artist?)null);

            // Act
            var isUpdated = _service.UpdateArtist(999, new ArtistCreateUpdateDto { Name = "Test", Country = "UK" });

            // Assert
            Assert.False(isUpdated);
            _artistRepoMock.Verify(r => r.Update(It.IsAny<Artist>()), Times.Never);
        }

        [Fact]
        public void DeleteArtist_ExistingArtist_ReturnsTrueAndCallsDeleteOnce()
        {
            // Arrange
            var artist = new Artist { Id = 1, Name = "Arctic Monkeys", Country = "UK" };
            _artistRepoMock.Setup(r => r.GetById(1)).Returns(artist);
            _songRepoMock.Setup(r => r.GetByArtistId(1)).Returns(new List<Song>
            {
                new() { Id = 10, Title = "505", Duration = 253, Genre = "Indie Rock", ArtistId = 1 }
            });

            // Act
            var isDeleted = _service.DeleteArtist(1);

            // Assert
            Assert.True(isDeleted);
            _artistRepoMock.Verify(r => r.Delete(artist), Times.Once);
        }

        [Fact]
        public void GetArtistStatistics_WithSongs_CalculatesCorrectMetrics()
        {
            // Arrange
            var artist = new Artist { Id = 1, Name = "The Neighbourhood", Country = "USA" };
            var songs = new List<Song>
            {
                new() { Id = 1, Title = "Good Grief", Duration = 215, Genre = "Indie Rock", ArtistId = 1 },
                new() { Id = 2, Title = "OMG", Duration = 185, Genre = "Indie Rock", ArtistId = 1 },
                new() { Id = 3, Title = "Daddy Issues", Duration = 260, Genre = "Alt Pop", ArtistId = 1 }
            };
            _artistRepoMock.Setup(r => r.GetById(1)).Returns(artist);
            _songRepoMock.Setup(r => r.GetByArtistId(1)).Returns(songs);

            // Act
            var stats = _service.GetArtistStatistics(1);

            // Assert
            Assert.NotNull(stats);
            Assert.Equal(3, stats.SongsCount);
            Assert.Equal(660, stats.TotalDurationSeconds);
            Assert.Equal(220.0, stats.AverageDurationSeconds);
            Assert.Equal("Indie Rock", stats.TopGenre);
            Assert.Equal(60.0, stats.LimitUsagePercent);
        }

        [Fact]
        public void GetArtistStatistics_NonExistingArtist_ReturnsNull()
        {
            // Arrange
            _artistRepoMock.Setup(r => r.GetById(404)).Returns((Artist?)null);

            // Act
            var stats = _service.GetArtistStatistics(404);

            // Assert
            Assert.Null(stats);
        }
    }
}