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
        [DataRow("Character", "characterId")]
        [DataRow("Event", "eventId")]
        [DataRow("Film", "filmId")]
        [DataRow("Place", "placeId")]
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

        [TestMethod]
        public async Task RohanConflictLinksParticipantsAndPlaceToTheBookAndFilm()
        {
            using var app = new WebApplicationFactory<Program>();
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

            var conflict = await client.GetFromJsonAsync<JsonElement>("/Event/1");
            Assert.AreEqual("Wulf's invasion of Rohan", conflict.GetProperty("name").GetString());
            Assert.AreEqual("Third Age", conflict.GetProperty("age").GetString());
            Assert.AreEqual(2758, conflict.GetProperty("startYear").GetInt32());
            Assert.AreEqual(2759, conflict.GetProperty("endYear").GetInt32());

            var placeId = conflict.GetProperty("placeId").GetInt32();
            var place = await client.GetFromJsonAsync<JsonElement>($"/Place/{placeId}");
            Assert.AreEqual("Rohan", place.GetProperty("name").GetString());

            var characterIds = conflict.GetProperty("characterIds").EnumerateArray().Select(id => id.GetInt32());
            var characters = await Task.WhenAll(characterIds.Select(id => client.GetFromJsonAsync<JsonElement>($"/Character/{id}")));
            CollectionAssert.AreEquivalent(
                new[] { "Helm Hammerhand", "Wulf", "Fréaláf Hildeson" },
                characters.Select(character => character.GetProperty("name").GetString()).ToArray());
            Assert.IsTrue(characters.All(character => character.GetProperty("placeId").GetInt32() == placeId));

            var source = conflict.GetProperty("source");
            var bookId = source.GetProperty("bookId").GetInt32();
            var section = source.GetProperty("section").GetString();
            var filmId = conflict.GetProperty("filmIds").EnumerateArray().Single().GetInt32();
            var book = await client.GetFromJsonAsync<JsonElement>($"/Book/{bookId}");
            var film = await client.GetFromJsonAsync<JsonElement>($"/Film/{filmId}");
            Assert.AreEqual("The Return of the King", book.GetProperty("name").GetString());
            Assert.AreEqual("The Lord of the Rings: The War of the Rohirrim", film.GetProperty("name").GetString());
            Assert.AreEqual("Appendix A: The House of Eorl", section);
            Assert.AreEqual(section, film.GetProperty("sourceSection").GetString());
            Assert.AreEqual(bookId, film.GetProperty("sourceBookId").GetInt32());

            foreach (var record in characters.Append(place).Append(conflict))
            {
                var recordSource = record.GetProperty("source");
                Assert.AreEqual(bookId, recordSource.GetProperty("bookId").GetInt32());
                Assert.AreEqual(section, recordSource.GetProperty("section").GetString());
                Assert.IsTrue(Uri.TryCreate(recordSource.GetProperty("url").GetString(), UriKind.Absolute, out _));
                Assert.IsTrue(record.GetProperty("filmIds").EnumerateArray().Any(id => id.GetInt32() == filmId));
            }
        }

        [TestMethod]
        public async Task DepartureFromRivendellLinksAllNineMembersOfTheFellowship()
        {
            using var app = new WebApplicationFactory<Program>();
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

            var departure = await client.GetFromJsonAsync<JsonElement>("/Event/9");
            var characterIds = departure.GetProperty("characterIds").EnumerateArray().Select(id => id.GetInt32());
            var members = await Task.WhenAll(characterIds.Select(id => client.GetFromJsonAsync<JsonElement>($"/Character/{id}")));

            CollectionAssert.AreEquivalent(
                new[]
                {
                    "Frodo Baggins", "Samwise Gamgee", "Meriadoc Brandybuck", "Peregrin Took",
                    "Aragorn", "Boromir", "Legolas", "Gimli", "Gandalf"
                },
                members.Select(character => character.GetProperty("name").GetString()).ToArray());
        }

        [DataTestMethod]
        [DataRow(2, "Third Age", 2754, "Edoras", "Freca", "The Return of the King", "The Lord of the Rings: The War of the Rohirrim")]
        [DataRow(3, "First Age", 510, "Gondolin", "Idril Celebrindal", "The Fall of Gondolin", null)]
        [DataRow(4, "Second Age", 3319, "Númenor", "Elendil", "The Silmarillion", null)]
        [DataRow(5, "Third Age", 2941, "Lake-town", "Bard the Bowman", "The Hobbit", "The Hobbit: The Battle of the Five Armies")]
        [DataRow(6, "Third Age", 2941, "Lonely Mountain", "Thorin Oakenshield", "The Hobbit", "The Hobbit: The Battle of the Five Armies")]
        [DataRow(7, "Third Age", 3019, "Mount Doom", "Gollum", "The Return of the King", "The Lord of the Rings: The Return of the King")]
        [DataRow(8, "Third Age", 3018, "Rivendell", "Elrond", "The Fellowship of the Ring", "The Lord of the Rings: The Fellowship of the Ring")]
        [DataRow(9, "Third Age", 3018, "Rivendell", "Frodo Baggins", "The Fellowship of the Ring", "The Lord of the Rings: The Fellowship of the Ring")]
        [DataRow(10, "Third Age", 3019, "Moria", "Durin's Bane", "The Fellowship of the Ring", "The Lord of the Rings: The Fellowship of the Ring")]
        [DataRow(11, "Third Age", 3019, "Amon Hen", "Boromir", "The Fellowship of the Ring", "The Lord of the Rings: The Fellowship of the Ring")]
        [DataRow(12, "Third Age", 3019, "Hornburg", "Théoden", "The Two Towers", "The Lord of the Rings: The Two Towers")]
        [DataRow(13, "Third Age", 3019, "Isengard", "Treebeard", "The Two Towers", "The Lord of the Rings: The Two Towers")]
        [DataRow(14, "Third Age", 3019, "Ithilien", "Faramir", "The Two Towers", "The Lord of the Rings: The Two Towers")]
        [DataRow(15, "Third Age", 3019, "Cirith Ungol", "Shelob", "The Two Towers", "The Lord of the Rings: The Return of the King")]
        [DataRow(16, "Third Age", 3019, "Pelennor Fields", "Éowyn", "The Return of the King", "The Lord of the Rings: The Return of the King")]
        [DataRow(17, "Third Age", 3019, "Black Gate", "Aragorn", "The Return of the King", "The Lord of the Rings: The Return of the King")]
        [DataRow(18, "Third Age", 3021, "Grey Havens", "Galadriel", "The Return of the King", "The Lord of the Rings: The Return of the King")]
        [DataRow(19, "Third Age", 3018, "Old Forest", "Tom Bombadil", "The Fellowship of the Ring", null)]
        [DataRow(20, "Third Age", 3018, "The Prancing Pony", "Barliman Butterbur", "The Fellowship of the Ring", "The Lord of the Rings: The Fellowship of the Ring")]
        [DataRow(21, "Third Age", 3018, "Weathertop", "Witch-king of Angmar", "The Fellowship of the Ring", "The Lord of the Rings: The Fellowship of the Ring")]
        [DataRow(22, "Third Age", 3018, "Ford of Bruinen", "Glorfindel", "The Fellowship of the Ring", "The Lord of the Rings: The Fellowship of the Ring")]
        [DataRow(23, "Third Age", 3018, "Orthanc", "Gwaihir", "The Fellowship of the Ring", "The Lord of the Rings: The Fellowship of the Ring")]
        [DataRow(24, "Third Age", 3019, "Fangorn Forest", "Uglúk", "The Two Towers", "The Lord of the Rings: The Two Towers")]
        [DataRow(25, "Third Age", 3019, "Fangorn Forest", "Gandalf", "The Two Towers", "The Lord of the Rings: The Two Towers")]
        [DataRow(26, "Third Age", 3019, "Dead Marshes", "Gollum", "The Two Towers", "The Lord of the Rings: The Two Towers")]
        [DataRow(27, "Third Age", 3019, "Henneth Annûn", "Faramir", "The Two Towers", "The Lord of the Rings: The Two Towers")]
        [DataRow(28, "Third Age", 3019, "Paths of the Dead", "King of the Dead", "The Return of the King", "The Lord of the Rings: The Return of the King")]
        [DataRow(29, "Third Age", 3019, "Osgiliath", "Faramir", "The Return of the King", "The Lord of the Rings: The Return of the King")]
        [DataRow(30, "Third Age", 3019, "Minas Tirith", "Imrahil", "The Return of the King", "The Lord of the Rings: The Return of the King")]
        [DataRow(31, "Third Age", 3019, "Minas Tirith", "Beregond", "The Return of the King", "The Lord of the Rings: The Return of the King")]
        [DataRow(32, "Third Age", 3019, "Tower of Cirith Ungol", "Shagrat", "The Return of the King", "The Lord of the Rings: The Return of the King")]
        [DataRow(33, "Third Age", 3019, "Minas Tirith", "Aragorn", "The Return of the King", "The Lord of the Rings: The Return of the King")]
        [DataRow(34, "Third Age", 3019, "The Shire", "Saruman", "The Return of the King", null)]
        public async Task AdditionalEventsLinkToTheirPlacesParticipantsAndSources(
            int eventId, string age, int year, string placeName, string participantName, string bookTitle, string? filmTitle)
        {
            using var app = new WebApplicationFactory<Program>();
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

            var entry = await client.GetFromJsonAsync<JsonElement>($"/Event/{eventId}");
            Assert.AreEqual(age, entry.GetProperty("age").GetString());
            Assert.AreEqual(year, entry.GetProperty("startYear").GetInt32());

            var placeId = entry.GetProperty("placeId").GetInt32();
            var place = await client.GetFromJsonAsync<JsonElement>($"/Place/{placeId}");
            Assert.AreEqual(placeName, place.GetProperty("name").GetString());

            var participants = await Task.WhenAll(entry.GetProperty("characterIds").EnumerateArray()
                .Select(id => client.GetFromJsonAsync<JsonElement>($"/Character/{id.GetInt32()}")));
            Assert.IsTrue(participants.Any(participant => participant.GetProperty("name").GetString() == participantName));

            var source = entry.GetProperty("source");
            var bookId = source.GetProperty("bookId").GetInt32();
            var book = await client.GetFromJsonAsync<JsonElement>($"/Book/{bookId}");
            Assert.AreEqual(bookTitle, book.GetProperty("name").GetString());
            Assert.IsFalse(string.IsNullOrWhiteSpace(source.GetProperty("section").GetString()));
            Assert.IsTrue(Uri.TryCreate(source.GetProperty("url").GetString(), UriKind.Absolute, out _));

            var filmIds = entry.GetProperty("filmIds");
            if (filmTitle is null)
            {
                Assert.AreEqual(0, filmIds.GetArrayLength());
            }
            else
            {
                var filmId = filmIds.EnumerateArray().Single().GetInt32();
                var film = await client.GetFromJsonAsync<JsonElement>($"/Film/{filmId}");
                Assert.AreEqual(filmTitle, film.GetProperty("name").GetString());
            }
        }

        [TestMethod]
        public async Task FlightToTheFordKeepsItsLiteraryParticipantWhenTheFilmChangesTheRole()
        {
            using var app = new WebApplicationFactory<Program>();
            using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

            var flight = await client.GetFromJsonAsync<JsonElement>("/Event/22");
            var glorfindel = await client.GetFromJsonAsync<JsonElement>("/Character/40");
            var arwen = await client.GetFromJsonAsync<JsonElement>("/Character/37");
            var filmId = flight.GetProperty("filmIds").EnumerateArray().Single().GetInt32();
            var participants = flight.GetProperty("characterIds").EnumerateArray().Select(id => id.GetInt32()).ToArray();

            CollectionAssert.Contains(participants, glorfindel.GetProperty("characterId").GetInt32());
            CollectionAssert.DoesNotContain(participants, arwen.GetProperty("characterId").GetInt32());
            Assert.AreEqual(0, glorfindel.GetProperty("filmIds").GetArrayLength());
            Assert.IsTrue(arwen.GetProperty("filmIds").EnumerateArray().Any(id => id.GetInt32() == filmId));
        }
    }
}
