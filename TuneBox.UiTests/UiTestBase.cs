using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Support.UI;

namespace TuneBox.UiTests
{
    public abstract class UiTestBase : IDisposable
    {
        protected const string BaseUrl = "https://localhost:7200";
        protected readonly IWebDriver Driver;
        protected readonly WebDriverWait Wait;

        protected UiTestBase()
        {
            var options = new EdgeOptions
            {
                AcceptInsecureCertificates = true
            };
            options.AddArgument("--window-size=1440,900");
            // запустити у фоновому режимі без вікна браузера:
            // options.AddArgument("--headless=new");

            Driver = new EdgeDriver(options);
            Wait = new WebDriverWait(Driver, TimeSpan.FromSeconds(10));
        }

        protected IWebElement WaitVisible(By locator)
        {
            return Wait.Until(d =>
            {
                try
                {
                    var el = d.FindElement(locator);
                    return el.Displayed ? el : null;
                }
                catch (NoSuchElementException)
                {
                    return null;
                }
                catch (StaleElementReferenceException)
                {
                    return null;
                }
            })!;
        }

        protected IWebElement WaitClickable(By locator)
        {
            return Wait.Until(d =>
            {
                try
                {
                    var el = d.FindElement(locator);
                    return el.Displayed && el.Enabled ? el : null;
                }
                catch (NoSuchElementException)
                {
                    return null;
                }
                catch (StaleElementReferenceException)
                {
                    return null;
                }
            })!;
        }

        protected void FillInput(By locator, string value)
        {
            var el = WaitVisible(locator);
            el.Clear();
            el.SendKeys(value);
        }

        protected void Click(By locator)
        {
            var el = WaitClickable(locator);
            ((IJavaScriptExecutor)Driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", el);
            el.Click();
        }

        protected static string Unique(string prefix) => $"{prefix}_{Guid.NewGuid():N}"[..Math.Min(prefix.Length + 7, 24)];

        protected void CreateArtistViaUi(string name, string country = "Ukraine")
        {
            Driver.Navigate().GoToUrl($"{BaseUrl}/Artists/Create");
            FillInput(By.Id("artist-name"), name);
            FillInput(By.Id("artist-country"), country);
            Click(By.Id("btn-save-artist"));
            WaitVisible(By.Id("alert-success"));
        }

        protected void DeleteArtistViaUi(string name)
        {
            Driver.Navigate().GoToUrl($"{BaseUrl}/Artists");
            var cards = Driver.FindElements(By.XPath($"//article[.//h3[normalize-space()='{name}']]"));
            if (cards.Count == 0) return;

            var deleteBtn = cards[0].FindElement(By.XPath(".//button[contains(text(),'Видалити')]"));
            ((IJavaScriptExecutor)Driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", deleteBtn);
            deleteBtn.Click();
            WaitVisible(By.Id("alert-success"));
        }

        protected void CreateSongViaUi(string title, int duration, string genre, string artistName)
        {
            Driver.Navigate().GoToUrl($"{BaseUrl}/Songs/Create");
            FillInput(By.Id("song-title"), title);
            FillInput(By.Id("song-duration"), duration.ToString());
            FillInput(By.Id("song-genre"), genre);

            var selectEl = new SelectElement(WaitVisible(By.Id("song-artist-id")));
            var matchingOption = selectEl.Options.First(o => o.Text.Contains(artistName));
            selectEl.SelectByValue(matchingOption.GetAttribute("value")!);

            Click(By.Id("btn-save-song"));
            WaitVisible(By.Id("alert-success"));
        }

        protected void DeletePlaylistByNameViaUi(string playlistName)
        {
            Driver.Navigate().GoToUrl($"{BaseUrl}/Playlists");
            var cards = Driver.FindElements(By.XPath($"//article[.//h3[normalize-space()='{playlistName}']]"));
            if (cards.Count == 0) return;

            var deleteBtn = cards[0].FindElement(By.XPath(".//button[contains(text(),'Видалити')]"));
            ((IJavaScriptExecutor)Driver).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", deleteBtn);
            deleteBtn.Click();
            WaitVisible(By.Id("alert-success"));
        }

        public void Dispose()
        {
            Driver.Quit();
            Driver.Dispose();
        }
    }
}