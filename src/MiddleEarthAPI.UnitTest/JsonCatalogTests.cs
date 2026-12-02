using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiddleEarthAPI.Data;
using System;
using System.IO;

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
            var directory = Directory.CreateTempSubdirectory();
            try
            {
                var records = Path.Combine(AppContext.BaseDirectory, "Data", "Records");
                foreach (var source in Directory.EnumerateFiles(records, "*.json"))
                {
                    File.Copy(source, Path.Combine(directory.FullName, Path.GetFileName(source)));
                }

                var target = Path.Combine(directory.FullName, file);
                if (json is null)
                {
                    File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "invalid-books.json"), target, overwrite: true);
                }
                else
                {
                    File.WriteAllText(target, json);
                }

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
