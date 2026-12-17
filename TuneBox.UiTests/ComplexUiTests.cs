using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace TuneBox.UiTests
{
    [Collection("UI Tests")]
    public class ComplexUiTests : UiTestBase
    {
        [Fact]
        public void E2E_ArtistAndSongLifecycle_UpdatesStatisticsAndCascadeDeletes()
        {
            var artistName = Unique("E2EArt");
            var initialTitle = Unique("InitSong");
            var updatedTitle = Unique("UpdSong");

            try
            {
                // 1. Створення виконавця та пісні
                CreateArtistViaUi(artistName, "Ireland");
                CreateSongViaUi(initialTitle, 180, "PostPunk", artistName);

                // 2. Редагування пісні
                Driver.Navigate().GoToUrl($"{BaseUrl}/Songs");
                var songCard = WaitVisible(By.XPath($"//article[.//h3[normalize-space()='{initialTitle}']]"));
                songCard.FindElement(By.XPath(".//a[contains(text(),'Редагувати')]")).Click();

                FillInput(By.Id("song-title"), updatedTitle);
                FillInput(By.Id("song-duration"), "240");
                Click(By.Id("btn-save-song"));
                WaitVisible(By.Id("alert-success"));

                // 3. Перевірка статистики виконавця
                Driver.Navigate().GoToUrl($"{BaseUrl}/Artists");
                var artistCard = WaitVisible(By.XPath($"//article[.//h3[normalize-space()='{artistName}']]"));
                artistCard.FindElement(By.XPath(".//a[contains(text(),'Статистика')]")).Click();

                Assert.Equal(artistName, WaitVisible(By.Id("artist-details-name")).Text);
                Assert.Contains("1 / 5", WaitVisible(By.Id("stat-songs-limit")).Text);
                Assert.Contains("240", WaitVisible(By.Id("stat-total-duration")).Text);
                Assert.Equal("PostPunk", WaitVisible(By.Id("stat-top-genre")).Text);
                Assert.Contains(updatedTitle, Driver.PageSource);

                // 4. Каскадне видалення виконавця та перевірка зникнення пісні
                DeleteArtistViaUi(artistName);
                Driver.Navigate().GoToUrl($"{BaseUrl}/Songs");
                Wait.Until(d => d.Url.Contains("/Songs"));
                Assert.DoesNotContain(updatedTitle, Driver.PageSource);
            }
            catch
            {
                DeleteArtistViaUi(artistName);
                throw;
            }
        }

        [Fact]
        public void E2E_MaxSongsPerArtistLimit_BlocksSixthSongInUi()
        {
            var artistName = Unique("MaxLimArt");

            try
            {
                CreateArtistViaUi(artistName, "UK");

                // Додаємо 5 дозволених пісень (рівно до межі MaxSongsPerArtist = 5)
                for (int i = 1; i <= 5; i++)
                {
                    CreateSongViaUi(Unique($"Track{i}"), 150 + i * 10, "Indie", artistName);
                }

                // Спроба додати 6-ту пісню
                Driver.Navigate().GoToUrl($"{BaseUrl}/Songs/Create");
                FillInput(By.Id("song-title"), Unique("Track6"));
                FillInput(By.Id("song-duration"), "200");
                FillInput(By.Id("song-genre"), "Indie");

                var select = new SelectElement(WaitVisible(By.Id("song-artist-id")));
                var opt = select.Options.First(o => o.Text.Contains(artistName));
                select.SelectByValue(opt.GetAttribute("value")!);

                Click(By.Id("btn-save-song"));

                var validation = WaitVisible(By.Id("validation-summary"));
                Assert.Contains("maximum allowed number of songs (5)", validation.Text);
            }
            finally
            {
                DeleteArtistViaUi(artistName);
            }
        }

        [Fact]
        public void E2E_PlaylistWorkflow_AddSongDuplicateLockAndDeleteProtection()
        {
            var artistName = Unique("PlArt");
            var songTitle = Unique("PlSong");
            var playlistName = Unique("LockList");

            try
            {
                CreateArtistViaUi(artistName, "USA");
                CreateSongViaUi(songTitle, 220, "Pop", artistName);

                // 1. Створення плейлиста
                Driver.Navigate().GoToUrl($"{BaseUrl}/Playlists/Create");
                FillInput(By.Id("playlist-name"), playlistName);
                FillInput(By.Id("playlist-description"), "E2E lock test");
                Click(By.Id("btn-save-playlist"));
                WaitVisible(By.Id("playlist-details-name"));

                // 2. Додавання пісні
                var select = new SelectElement(WaitVisible(By.Id("playlist-song-select")));
                var songOption = select.Options.First(o => o.Text.Contains(songTitle));
                select.SelectByValue(songOption.GetAttribute("value")!);
                Click(By.Id("btn-add-song-to-playlist"));

                WaitVisible(By.Id("alert-success"));
                Assert.Contains("1 / 10", WaitVisible(By.Id("playlist-songs-count")).Text);
                Assert.Contains("220 /", WaitVisible(By.Id("playlist-total-duration")).Text);

                // 3. Повторна спроба додати ту саму пісню (дублікат)
                select = new SelectElement(WaitVisible(By.Id("playlist-song-select")));
                songOption = select.Options.First(o => o.Text.Contains(songTitle));
                select.SelectByValue(songOption.GetAttribute("value")!);
                Click(By.Id("btn-add-song-to-playlist"));

                var dupError = WaitVisible(By.Id("alert-error"));
                Assert.Contains("already in playlist", dupError.Text);

                // 4. Блокування плейлиста та спроба видалення
                Click(By.Id("btn-toggle-lock"));
                WaitVisible(By.Id("playlist-lock-badge"));

                Click(By.Id("btn-delete-playlist"));
                var lockDeleteError = WaitVisible(By.Id("alert-error"));
                Assert.Contains("Cannot delete a locked playlist", lockDeleteError.Text);

                // 5. Розблокування та видалення
                var plCard = WaitVisible(By.XPath($"//article[.//h3[normalize-space()='{playlistName}']]"));
                plCard.FindElement(By.XPath(".//a[contains(text(),'Відкрити')]")).Click();

                Click(By.Id("btn-toggle-lock"));
                WaitVisible(By.Id("alert-success"));

                Click(By.Id("btn-delete-playlist"));
                WaitVisible(By.Id("alert-success"));
            }
            finally
            {
                DeleteArtistViaUi(artistName);
            }
        }

        [Fact]
        public void E2E_AutoGeneratePlaylistByGenre_RespectsDurationLimit()
        {
            var artistName = Unique("GenArt");
            var uniqueGenre = Unique("Genre");
            var playlistName = Unique("AutoMix");
            var song1 = Unique("Short");
            var song2 = Unique("Medium");
            var song3 = Unique("Long");

            try
            {
                CreateArtistViaUi(artistName, "Germany");
                CreateSongViaUi(song1, 120, uniqueGenre, artistName);
                CreateSongViaUi(song2, 180, uniqueGenre, artistName);
                CreateSongViaUi(song3, 400, uniqueGenre, artistName);

                Driver.Navigate().GoToUrl($"{BaseUrl}/Playlists/Generate");
                FillInput(By.Id("generate-name"), playlistName);
                FillInput(By.Id("generate-genre"), uniqueGenre);
                FillInput(By.Id("generate-max-duration"), "350");
                Click(By.Id("btn-generate-playlist"));

                var alert = WaitVisible(By.Id("alert-success"));
                Assert.Contains(playlistName, alert.Text);

                // Має потрапити лише 2 пісні (120 + 180 = 300с <= 350с), третя на 400с не влізає
                Assert.StartsWith("2 /", WaitVisible(By.Id("playlist-songs-count")).Text);
                Assert.StartsWith("300 /", WaitVisible(By.Id("playlist-total-duration")).Text);

                var songsGrid = WaitVisible(By.Id("playlist-songs-grid"));
                Assert.Contains(song1, songsGrid.Text);
                Assert.Contains(song2, songsGrid.Text);
                Assert.DoesNotContain(song3, songsGrid.Text);
            }
            finally
            {
                DeletePlaylistByNameViaUi(playlistName);
                DeleteArtistViaUi(artistName);
            }
        }

        [Fact]
        public void E2E_SongsSearchValidation_InvalidDurationRangeThenValidFilter()
        {
            var artistName = Unique("RangeArt");
            var shortSong = Unique("ShortT");
            var longSong = Unique("LongT");

            try
            {
                CreateArtistViaUi(artistName, "France");
                CreateSongViaUi(shortSong, 100, "Electro", artistName);
                CreateSongViaUi(longSong, 300, "Electro", artistName);

                // 1. Некоректний діапазон (min > max)
                Driver.Navigate().GoToUrl($"{BaseUrl}/Songs");
                FillInput(By.Id("filter-min-duration"), "400");
                FillInput(By.Id("filter-max-duration"), "100");
                Click(By.Id("btn-filter-songs"));

                var searchError = WaitVisible(By.Id("search-error"));
                Assert.Contains("Minimum duration cannot exceed maximum duration", searchError.Text);

                // 2. Виправлення діапазону та фільтрація за виконавцем
                FillInput(By.Id("filter-query"), artistName);
                FillInput(By.Id("filter-min-duration"), "250");
                FillInput(By.Id("filter-max-duration"), "350");
                Click(By.Id("btn-filter-songs"));

                var grid = WaitVisible(By.Id("songs-grid"));
                Assert.Contains(longSong, grid.Text);
                Assert.DoesNotContain(shortSong, grid.Text);
                Assert.Empty(Driver.FindElements(By.Id("search-error")));
            }
            finally
            {
                DeleteArtistViaUi(artistName);
            }
        }
    }
}