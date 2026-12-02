using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace MiddleEarthAPI.UnitTest.Controllers
{
    [TestClass]
    public class CatalogRoutesTests
    {
        [DataTestMethod]
        [DataRow("Author", "authorId")]
        [DataRow("Book", "bookId")]
        [DataRow("Film", "filmId")]
        [DataRow("Publisher", "publisherId")]
        public async Task CatalogRoutesReturnListDetailAndNotFound(string resource, string idField)
        {
            using var app = new WebApplicationFactory<Program>();
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });

            var items = await client.GetFromJsonAsync<JsonElement[]>($"/{resource}");
            Assert.IsNotNull(items);
            var listed = items.Single(item => item.GetProperty(idField).GetInt32() == 1);
            var detail = await client.GetFromJsonAsync<JsonElement>($"/{resource}/1");
            Assert.AreEqual(1, detail.GetProperty(idField).GetInt32());
            Assert.AreEqual(listed.GetProperty("name").GetString(), detail.GetProperty("name").GetString());

            using var missing = await client.GetAsync($"/{resource}/2147483647");
            Assert.AreEqual(HttpStatusCode.NotFound, missing.StatusCode);
        }

        [TestMethod]
        public async Task BookDetailResolvesEditionAndContributors()
        {
            using var app = new WebApplicationFactory<Program>();
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });

            var book = await client.GetFromJsonAsync<JsonElement>("/Book/1");
            Assert.AreEqual("1977-09-15", book.GetProperty("originalReleaseDate").GetString());
            Assert.AreEqual("George Allen & Unwin", book.GetProperty("publisher").GetString());
            Assert.AreEqual("First UK edition", book.GetProperty("edition").GetString());
            Assert.IsTrue(book.GetProperty("sourceUrl").GetString()!.StartsWith("https://", StringComparison.Ordinal));

            var contributors = book.GetProperty("authors").EnumerateArray()
                .Select(author => (author.GetProperty("name").GetString(), author.GetProperty("role").GetString()))
                .ToArray();
            CollectionAssert.AreEqual(
                new[] { ("John Ronald Reuel (J.R.R.) Tolkien", "Writer"), ("Christopher John Reuel Tolkien", "Editor") },
                contributors);

            using var testBook = await client.GetAsync("/Book/2");
            Assert.AreEqual(HttpStatusCode.NotFound, testBook.StatusCode);
        }

        [TestMethod]
        public async Task AuthorDetailIncludesBiographicalDatesAndSource()
        {
            using var app = new WebApplicationFactory<Program>();
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

            var author = await client.GetFromJsonAsync<JsonElement>("/Author/2");
            Assert.AreEqual("1924-11-21", author.GetProperty("birthDate").GetString());
            Assert.AreEqual("2020-01-16", author.GetProperty("deathDate").GetString());
            StringAssert.Contains(author.GetProperty("biography").GetString()!, "The Silmarillion");
            Assert.IsTrue(Uri.TryCreate(author.GetProperty("sourceUrl").GetString(), UriKind.Absolute, out _));
        }

        [TestMethod]
        public async Task FilmDetailLinksToItsLiterarySource()
        {
            using var app = new WebApplicationFactory<Program>();
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

            var film = await client.GetFromJsonAsync<JsonElement>("/Film/4");
            Assert.AreEqual("Peter Jackson", film.GetProperty("director").GetString());
            Assert.AreEqual(2012, film.GetProperty("releaseYear").GetInt32());
            Assert.IsTrue(Uri.TryCreate(film.GetProperty("sourceUrl").GetString(), UriKind.Absolute, out _));

            var bookId = film.GetProperty("sourceBookId").GetInt32();
            var book = await client.GetFromJsonAsync<JsonElement>($"/Book/{bookId}");
            Assert.AreEqual("The Hobbit", book.GetProperty("name").GetString());
        }

        [TestMethod]
        public async Task HistoryOfMiddleEarthExposesAllTwelveVolumes()
        {
            using var app = new WebApplicationFactory<Program>();
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

            var books = await client.GetFromJsonAsync<JsonElement[]>("/Book");
            Assert.IsNotNull(books);
            const string seriesName = "The History of Middle-earth";
            var volumes = books.Where(book => book.TryGetProperty("series", out var series) && series.GetString() == seriesName).ToArray();

            CollectionAssert.AreEqual(
                Enumerable.Range(1, 12).ToArray(),
                volumes.Select(book => book.GetProperty("volumeNumber").GetInt32()).ToArray());
            Assert.AreEqual("The Book of Lost Tales, Part I", volumes[0].GetProperty("name").GetString());
            Assert.AreEqual("The Peoples of Middle-earth", volumes[^1].GetProperty("name").GetString());

            foreach (var volume in volumes)
            {
                var bookId = volume.GetProperty("bookId").GetInt32();
                var detail = await client.GetFromJsonAsync<JsonElement>($"/Book/{bookId}");
                Assert.AreEqual(seriesName, detail.GetProperty("series").GetString());
                Assert.AreEqual(volume.GetProperty("volumeNumber").GetInt32(), detail.GetProperty("volumeNumber").GetInt32());
                Assert.AreEqual("First UK edition", detail.GetProperty("edition").GetString());
                Assert.IsTrue(Uri.TryCreate(detail.GetProperty("sourceUrl").GetString(), UriKind.Absolute, out _));
                var contributors = detail.GetProperty("authors").EnumerateArray()
                    .Select(author => (author.GetProperty("name").GetString(), author.GetProperty("role").GetString()))
                    .ToArray();
                CollectionAssert.AreEqual(
                    new[] { ("John Ronald Reuel (J.R.R.) Tolkien", "Writer"), ("Christopher John Reuel Tolkien", "Editor") },
                    contributors);
            }
        }

        [DataTestMethod]
        [DataRow(10, "The Adventures of Tom Bombadil", null)]
        [DataRow(11, "Beren and Lúthien", "Christopher John Reuel Tolkien")]
        [DataRow(12, "The Fall of Gondolin", "Christopher John Reuel Tolkien")]
        [DataRow(13, "The Nature of Middle-earth", "Carl F. Hostetter")]
        [DataRow(14, "The Fall of Númenor", "Brian Sibley")]
        public async Task ExpandedBooksExposeSourcesAndEditorCredits(int bookId, string title, string? editor)
        {
            using var app = new WebApplicationFactory<Program>();
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

            var book = await client.GetFromJsonAsync<JsonElement>($"/Book/{bookId}");
            Assert.AreEqual(title, book.GetProperty("name").GetString());
            Assert.IsTrue(Uri.TryCreate(book.GetProperty("sourceUrl").GetString(), UriKind.Absolute, out _));
            var editors = book.GetProperty("authors").EnumerateArray()
                .Where(author => author.GetProperty("role").GetString() == "Editor")
                .Select(author => author.GetProperty("name").GetString())
                .ToArray();
            CollectionAssert.AreEqual(editor is null ? Array.Empty<string>() : new[] { editor }, editors);
        }

        [DataTestMethod]
        [DataRow(7, "The Hobbit", 1977, "Arthur Rankin Jr. and Jules Bass", 3)]
        [DataRow(8, "The Lord of the Rings", 1978, "Ralph Bakshi", 4)]
        [DataRow(9, "The Return of the King", 1980, "Arthur Rankin Jr. and Jules Bass", 6)]
        [DataRow(10, "The Lord of the Rings: The War of the Rohirrim", 2024, "Kenji Kamiyama", 6)]
        public async Task ExpandedFilmsExposeCreditsAndSources(int filmId, string title, int year, string director, int sourceBookId)
        {
            using var app = new WebApplicationFactory<Program>();
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

            var films = await client.GetFromJsonAsync<JsonElement[]>("/Film");
            Assert.IsNotNull(films);
            Assert.AreEqual(title, films.Single(film => film.GetProperty("filmId").GetInt32() == filmId).GetProperty("name").GetString());

            var detail = await client.GetFromJsonAsync<JsonElement>($"/Film/{filmId}");
            Assert.AreEqual(title, detail.GetProperty("name").GetString());
            Assert.AreEqual(year, detail.GetProperty("releaseYear").GetInt32());
            Assert.AreEqual(director, detail.GetProperty("director").GetString());
            Assert.AreEqual(sourceBookId, detail.GetProperty("sourceBookId").GetInt32());
            Assert.IsTrue(Uri.TryCreate(detail.GetProperty("sourceUrl").GetString(), UriKind.Absolute, out _));
        }

        [TestMethod]
        public async Task FilmSourcesCanIdentifyAnotherVolumeOrAnAppendix()
        {
            using var app = new WebApplicationFactory<Program>();
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

            var bakshi = await client.GetFromJsonAsync<JsonElement>("/Film/8");
            var additionalId = bakshi.GetProperty("additionalSourceBookIds").EnumerateArray().Single().GetInt32();
            var twoTowers = await client.GetFromJsonAsync<JsonElement>($"/Book/{additionalId}");
            Assert.AreEqual("The Two Towers", twoTowers.GetProperty("name").GetString());

            var rohirrim = await client.GetFromJsonAsync<JsonElement>("/Film/10");
            Assert.AreEqual("Appendix A: The House of Eorl", rohirrim.GetProperty("sourceSection").GetString());
        }
    }
}
