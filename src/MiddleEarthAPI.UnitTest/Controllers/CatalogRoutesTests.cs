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

            var contributors = book.GetProperty("authors").EnumerateArray()
                .Select(author => (author.GetProperty("name").GetString(), author.GetProperty("role").GetString()))
                .ToArray();
            CollectionAssert.AreEqual(
                new[] { ("John Ronald Reuel (J.R.R.) Tolkien", "Writer"), ("Christopher John Reuel Tolkien", "Editor") },
                contributors);

            using var testBook = await client.GetAsync("/Book/2");
            Assert.AreEqual(HttpStatusCode.NotFound, testBook.StatusCode);
        }
    }
}
