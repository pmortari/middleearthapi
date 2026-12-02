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
    }
}
