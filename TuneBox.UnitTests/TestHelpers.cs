using AutoMapper;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using TuneBox.Options;
using TuneBox.Profiles;

namespace TuneBox.UnitTests
{
    public static class TestHelpers
    {
        public static IMapper CreateMapper()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddAutoMapper(cfg => cfg.AddProfile<TuneBoxProfile>());
            return services.BuildServiceProvider().GetRequiredService<IMapper>();
        }

        public static Mock<IOptionsMonitor<TuneBoxOptions>> CreateOptionsMock(TuneBoxOptions? options = null)
        {
            var opts = options ?? new TuneBoxOptions
            {
                MaxSongsPerArtist = 5,
                MinSongDurationSeconds = 10,
                MaxSongDurationSeconds = 600,
                MaxSongsPerPlaylist = 10,
                MaxPlaylistDurationSeconds = 1800,
                MinAutoPlaylistDurationSeconds = 30,
                CacheDurationSeconds = 60
            };

            var mock = new Mock<IOptionsMonitor<TuneBoxOptions>>();
            mock.Setup(o => o.CurrentValue).Returns(opts);
            return mock;
        }

        public static IMemoryCache CreateMemoryCache()
        {
            return new MemoryCache(new MemoryCacheOptions());
        }
    }
}