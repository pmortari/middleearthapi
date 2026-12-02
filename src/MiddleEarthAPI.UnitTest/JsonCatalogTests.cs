using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiddleEarthAPI.Data;
using System;
using System.IO;
using System.Text.Json.Nodes;

namespace MiddleEarthAPI.UnitTest
{
    [TestClass]
    public class JsonCatalogTests
    {
        [DataTestMethod]
        [DataRow("books.json", null, "books.json", "publisherId")]
        [DataRow("authors.json", "[{\"authorId\":1,\"name\":\"First\"},{\"authorId\":1,\"name\":\"Second\"}]", "authors.json", "record #2: AuthorId")]
        [DataRow("bookAuthors.json", "[{\"bookAuthorId\":1,\"bookId\":1,\"authorId\":999,\"roleId\":1}]", "bookAuthors.json, record ID 1", "AuthorId references unknown ID 999")]
        [DataRow("roles.json", "[{", "roles.json", "LineNumber")]
        [DataRow("films.json", "[{\"filmId\":1,\"name\":\"Film\",\"releaseYear\":2001,\"director\":\"Director\",\"sourceBookId\":999,\"sourceUrl\":\"https://example.com\"}]", "films.json, record ID 1", "SourceBookId references unknown ID 999")]
        [DataRow("films.json", "[{\"filmId\":1,\"name\":\"Film\",\"releaseYear\":2001,\"director\":\"Director\",\"sourceBookId\":4,\"sourceUrl\":\"https://example.com\",\"additionalSourceBookIds\":[999]}]", "films.json, record ID 1", "AdditionalSourceBookIds references unknown ID 999")]
        [DataRow("films.json", "[{\"filmId\":1,\"name\":\"Film\",\"releaseYear\":2001,\"director\":\"Director\",\"sourceBookId\":4,\"sourceUrl\":\"https://example.com\",\"additionalSourceBookIds\":[4]}]", "films.json, record ID 1", "AdditionalSourceBookIds repeats source book ID 4")]
        public void InvalidCatalogReportsTheFileAndField(string file, string? json, string expectedFile, string expectedDetail)
        {
            AssertInvalidCatalog(file, target =>
            {
                if (json is null)
                {
                    File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "invalid-books.json"), target, overwrite: true);
                }
                else
                {
                    File.WriteAllText(target, json);
                }
            }, expectedFile, expectedDetail);
        }

        [DataTestMethod]
        [DataRow("characters.json", "source.bookId", "999", "Source.BookId references unknown ID 999")]
        [DataRow("characters.json", "placeId", "999", "PlaceId references unknown ID 999")]
        [DataRow("places.json", "filmIds", "[999]", "FilmIds references unknown ID 999")]
        [DataRow("places.json", "source.url", "\"relative/source\"", "Source.Url must be an absolute HTTP or HTTPS URL")]
        [DataRow("events.json", "placeId", "999", "PlaceId references unknown ID 999")]
        [DataRow("events.json", "characterIds", "[999]", "CharacterIds references unknown ID 999")]
        [DataRow("events.json", "endYear", "2757", "EndYear requires a StartYear and cannot precede it")]
        public void InvalidLoreRecordReportsTheChangedField(string file, string fieldPath, string jsonValue, string expectedDetail)
        {
            AssertInvalidCatalog(file, target =>
            {
                var records = JsonNode.Parse(File.ReadAllText(target))!.AsArray();
                var record = records[0]!.AsObject();
                var fields = fieldPath.Split('.');
                foreach (var field in fields[..^1])
                {
                    record = record[field]!.AsObject();
                }

                record[fields[^1]] = JsonNode.Parse(jsonValue);
                File.WriteAllText(target, records.ToJsonString());
            }, $"{file}, record ID 1", expectedDetail);
        }

        private static void AssertInvalidCatalog(string file, Action<string> change, string expectedFile, string expectedDetail)
        {
            var directory = Directory.CreateTempSubdirectory();
            try
            {
                var records = Path.Combine(AppContext.BaseDirectory, "Data", "Records");
                foreach (var source in Directory.EnumerateFiles(records, "*.json"))
                {
                    File.Copy(source, Path.Combine(directory.FullName, Path.GetFileName(source)));
                }

                change(Path.Combine(directory.FullName, file));

                var error = Assert.ThrowsException<InvalidDataException>(() => JsonCatalog.Load(directory.FullName));
                StringAssert.Contains(error.Message, expectedFile);
                StringAssert.Contains(error.Message, expectedDetail);
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }
    }
}
