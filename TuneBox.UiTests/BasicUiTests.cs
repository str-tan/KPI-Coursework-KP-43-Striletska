using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace TuneBox.UiTests
{
    [Collection("UI Tests")]
    public class BasicUiTests : UiTestBase
    {
        [Fact]
        public void Dashboard_DisplaysStatsAndNavigatesAcrossAllPages()
        {
            Driver.Navigate().GoToUrl(BaseUrl);

            Assert.True(int.TryParse(WaitVisible(By.Id("dashboard-artists-count")).Text, out _));
            Assert.True(int.TryParse(WaitVisible(By.Id("dashboard-songs-count")).Text, out _));
            Assert.True(int.TryParse(WaitVisible(By.Id("dashboard-playlists-count")).Text, out _));

            Click(By.Id("nav-artists"));
            Wait.Until(d => d.Url.Contains("/Artists"));
            Assert.Contains("Виконавці", WaitVisible(By.TagName("h2")).Text);

            Click(By.Id("nav-songs"));
            Wait.Until(d => d.Url.Contains("/Songs"));
            Assert.Contains("Пісні", WaitVisible(By.TagName("h2")).Text);

            Click(By.Id("nav-playlists"));
            Wait.Until(d => d.Url.Contains("/Playlists"));
            Assert.Contains("Плейлисти", WaitVisible(By.TagName("h2")).Text);

            Click(By.Id("nav-generate"));
            Wait.Until(d => d.Url.Contains("/Playlists/Generate"));
            Assert.Contains("Автогенерація", WaitVisible(By.TagName("h2")).Text);
        }

        [Fact]
        public void CreateArtist_ValidData_DisplaysSuccessAndNewCard()
        {
            var artistName = Unique("Artist");

            try
            {
                Driver.Navigate().GoToUrl($"{BaseUrl}/Artists/Create");
                FillInput(By.Id("artist-name"), artistName);
                FillInput(By.Id("artist-country"), "UK");
                Click(By.Id("btn-save-artist"));

                var alert = WaitVisible(By.Id("alert-success"));
                Assert.Contains(artistName, alert.Text);

                var grid = WaitVisible(By.Id("artists-grid"));
                Assert.Contains(artistName, grid.Text);
            }
            finally
            {
                DeleteArtistViaUi(artistName);
            }
        }

        [Fact]
        public void CreateArtist_NumericCountry_ShowsValidationError()
        {
            Driver.Navigate().GoToUrl($"{BaseUrl}/Artists/Create");
            FillInput(By.Id("artist-name"), Unique("InvalidArtist"));
            FillInput(By.Id("artist-country"), "12345");
            Click(By.Id("btn-save-artist"));

            var validation = WaitVisible(By.Id("validation-summary"));
            Assert.Contains("A country must be a text, not a number.", validation.Text);
            Assert.Contains("/Artists/Create", Driver.Url);
        }

        [Fact]
        public void CreateSong_ValidData_AppearsInSongsCatalog()
        {
            var artistName = Unique("SongArtist");
            var songTitle = Unique("Track");

            try
            {
                CreateArtistViaUi(artistName, "USA");
                CreateSongViaUi(songTitle, 215, "Indie Rock", artistName);

                var grid = WaitVisible(By.Id("songs-grid"));
                Assert.Contains(songTitle, grid.Text);
                Assert.Contains(artistName, grid.Text);
            }
            finally
            {
                DeleteArtistViaUi(artistName);
            }
        }

        [Fact]
        public void CreateSong_ExceedingMaxDuration_ShowsBusinessValidationError()
        {
            var artistName = Unique("LimitArtist");

            try
            {
                CreateArtistViaUi(artistName, "USA");

                Driver.Navigate().GoToUrl($"{BaseUrl}/Songs/Create");
                FillInput(By.Id("song-title"), Unique("TooLong"));
                FillInput(By.Id("song-duration"), "650");
                FillInput(By.Id("song-genre"), "Rock");

                var select = new SelectElement(WaitVisible(By.Id("song-artist-id")));
                var opt = select.Options.First(o => o.Text.Contains(artistName));
                select.SelectByValue(opt.GetAttribute("value")!);

                Click(By.Id("btn-save-song"));

                var validation = WaitVisible(By.Id("validation-summary"));
                Assert.Contains("600s", validation.Text);
                Assert.Contains("/Songs/Create", Driver.Url);
            }
            finally
            {
                DeleteArtistViaUi(artistName);
            }
        }

        [Fact]
        public void SongsFilter_ByQueryAndGenre_FiltersResultsCorrectly()
        {
            var artistName = Unique("FilterArt");
            var rockSong = Unique("RockHit");
            var popSong = Unique("PopHit");

            try
            {
                CreateArtistViaUi(artistName, "Canada");
                CreateSongViaUi(rockSong, 200, "AltRock", artistName);
                CreateSongViaUi(popSong, 190, "SynthPop", artistName);

                Driver.Navigate().GoToUrl($"{BaseUrl}/Songs");
                FillInput(By.Id("filter-query"), artistName);
                FillInput(By.Id("filter-genre"), "AltRock");
                Click(By.Id("btn-filter-songs"));

                var grid = WaitVisible(By.Id("songs-grid"));
                Assert.Contains(rockSong, grid.Text);
                Assert.DoesNotContain(popSong, grid.Text);

                Click(By.Id("btn-reset-song-filters"));
                var fullGrid = WaitVisible(By.Id("songs-grid"));
                Assert.Contains(popSong, fullGrid.Text);
            }
            finally
            {
                DeleteArtistViaUi(artistName);
            }
        }

        [Fact]
        public void CreateAndDeletePlaylist_ValidFlow_UpdatesPlaylistsPage()
        {
            var playlistName = Unique("MyList");

            Driver.Navigate().GoToUrl($"{BaseUrl}/Playlists/Create");
            FillInput(By.Id("playlist-name"), playlistName);
            FillInput(By.Id("playlist-description"), "Selenium test playlist");
            Click(By.Id("btn-save-playlist"));

            var successCreate = WaitVisible(By.Id("alert-success"));
            Assert.Contains(playlistName, successCreate.Text);
            Assert.Equal(playlistName, WaitVisible(By.Id("playlist-details-name")).Text);

            Click(By.Id("btn-delete-playlist"));
            var successDelete = WaitVisible(By.Id("alert-success"));
            Assert.Contains("видалено", successDelete.Text);
            Assert.DoesNotContain(playlistName, Driver.PageSource);
        }
    }
}