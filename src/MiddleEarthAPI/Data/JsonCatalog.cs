#nullable enable

using MiddleEarthAPI.Resources.DataTransferObjects.Response;
using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace MiddleEarthAPI.Data
{
    public sealed class JsonCatalog
    {
        private const string BooksFile = "books.json";
        private const string BookAuthorsFile = "bookAuthors.json";
        private const string FilmsFile = "films.json";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true
        };

        private readonly FrozenDictionary<int, AuthorRecord> _authors;
        private readonly FrozenDictionary<int, BookRecord> _books;
        private readonly FrozenDictionary<int, PublisherRecord> _publishers;
        private readonly FrozenDictionary<int, Film> _films;
        private readonly ILookup<int, Contribution> _contributions;

        private JsonCatalog(
            FrozenDictionary<int, AuthorRecord> authors,
            FrozenDictionary<int, BookRecord> books,
            FrozenDictionary<int, PublisherRecord> publishers,
            FrozenDictionary<int, Film> films,
            ILookup<int, Contribution> contributions)
        {
            _authors = authors;
            _books = books;
            _publishers = publishers;
            _films = films;
            _contributions = contributions;
        }

        public static JsonCatalog Load(string directory)
        {
            var authors = ReadIndex<AuthorRecord>(directory, "authors.json", nameof(Author.AuthorId), author => author.AuthorId);
            var books = ReadIndex<BookRecord>(directory, BooksFile, nameof(Book.BookId), book => book.BookId);
            var publishers = ReadIndex<PublisherRecord>(directory, "publishers.json", nameof(Publisher.PublisherId), publisher => publisher.PublisherId);
            var roles = ReadIndex<RoleRecord>(directory, "roles.json", nameof(RoleRecord.RoleId), role => role.RoleId);
            var bookAuthors = ReadIndex<BookAuthorRecord>(directory, BookAuthorsFile, nameof(BookAuthorRecord.BookAuthorId), link => link.BookAuthorId);
            var films = ReadIndex<Film>(directory, FilmsFile, nameof(Film.FilmId), film => film.FilmId);

            foreach (var book in books.Values)
            {
                Resolve(publishers, book.PublisherId, BooksFile, book.BookId, nameof(book.PublisherId));
            }

            foreach (var film in films.Values)
            {
                Resolve(books, film.SourceBookId, FilmsFile, film.FilmId, nameof(film.SourceBookId));
                if (film.AdditionalSourceBookIds is { } additionalIds)
                {
                    var sourceIds = new HashSet<int> { film.SourceBookId };
                    foreach (var id in additionalIds)
                    {
                        Resolve(books, id, FilmsFile, film.FilmId, nameof(film.AdditionalSourceBookIds));
                        if (!sourceIds.Add(id))
                        {
                            throw new InvalidDataException(
                                $"{FilmsFile}, record ID {film.FilmId}: {nameof(film.AdditionalSourceBookIds)} repeats source book ID {id}.");
                        }
                    }
                }
            }

            var contributions = bookAuthors.Values.OrderBy(link => link.BookAuthorId).ToLookup(
                link => Resolve(books, link.BookId, BookAuthorsFile, link.BookAuthorId, nameof(link.BookId)).BookId,
                link => new Contribution(
                    Resolve(authors, link.AuthorId, BookAuthorsFile, link.BookAuthorId, nameof(link.AuthorId)).Name,
                    Resolve(roles, link.RoleId, BookAuthorsFile, link.BookAuthorId, nameof(link.RoleId)).AuthorRole));

            return new JsonCatalog(authors, books, publishers, films, contributions);
        }

        public IReadOnlyList<Author> GetAuthors() => _authors.Values.OrderBy(author => author.AuthorId)
            .Select(author => new Author { AuthorId = author.AuthorId, Name = author.Name }).ToArray();

        public DetailedAuthor? GetAuthorById(int id) => _authors.TryGetValue(id, out var author)
            ? new DetailedAuthor
            {
                AuthorId = author.AuthorId,
                Name = author.Name,
                BirthDate = author.BirthDate,
                DeathDate = author.DeathDate,
                Biography = author.Biography,
                SourceUrl = author.SourceUrl
            }
            : null;

        public IReadOnlyList<Book> GetBooks() => _books.Values.OrderBy(book => book.BookId)
            .Select(book => new Book
            {
                BookId = book.BookId,
                Name = book.Name,
                OriginalReleaseDate = book.OriginalReleaseDate,
                Pages = book.Pages,
                Series = book.Series,
                VolumeNumber = book.VolumeNumber
            }).ToArray();

        public DetailedBook? GetBookById(int id)
        {
            if (!_books.TryGetValue(id, out var book))
            {
                return null;
            }

            return new DetailedBook
            {
                BookId = book.BookId,
                Name = book.Name,
                OriginalReleaseDate = book.OriginalReleaseDate,
                Pages = book.Pages,
                Series = book.Series,
                VolumeNumber = book.VolumeNumber,
                Publisher = _publishers[book.PublisherId].Name,
                Edition = book.Edition,
                SourceUrl = book.SourceUrl,
                Authors = _contributions[id].Select(author => new BookWriter { Name = author.Name, Role = author.Role }).ToArray()
            };
        }

        public IReadOnlyList<Publisher> GetPublishers() => _publishers.Values.OrderBy(publisher => publisher.PublisherId)
            .Select(publisher => new Publisher { PublisherId = publisher.PublisherId, Name = publisher.Name }).ToArray();

        public DetailedPublisher? GetPublisherById(int id) => _publishers.TryGetValue(id, out var publisher)
            ? new DetailedPublisher { PublisherId = publisher.PublisherId, Name = publisher.Name }
            : null;

        public IReadOnlyList<Film> GetFilms() => _films.Values.OrderBy(film => film.FilmId).ToArray();

        public Film? GetFilmById(int id) => _films.GetValueOrDefault(id);

        private static FrozenDictionary<int, T> ReadIndex<T>(
            string directory, string file, string idField, Func<T, int> getId) where T : class
        {
            var path = Path.Combine(directory, file);
            T?[] records;
            try
            {
                using var stream = File.OpenRead(path);
                records = JsonSerializer.Deserialize<T?[]>(stream, JsonOptions)
                    ?? throw new InvalidDataException($"{path}: expected an array of records.");
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException($"{path}: {exception.Message}", exception);
            }
            catch (IOException exception)
            {
                throw new InvalidDataException($"Could not read catalog file '{path}'.", exception);
            }

            var index = new Dictionary<int, T>();
            for (var position = 0; position < records.Length; position++)
            {
                var record = records[position] ?? throw new InvalidDataException($"{path}, record #{position + 1}: expected an object.");
                var id = getId(record);
                if (id <= 0 || !index.TryAdd(id, record))
                {
                    throw new InvalidDataException($"{path}, record #{position + 1}: {idField} must be positive and unique (found {id}).");
                }
            }

            return index.ToFrozenDictionary();
        }

        private static T Resolve<T>(FrozenDictionary<int, T> records, int id, string file, int recordId, string field)
        {
            if (!records.TryGetValue(id, out var record))
            {
                throw new InvalidDataException($"{file}, record ID {recordId}: {field} references unknown ID {id}.");
            }

            return record;
        }

        private sealed record AuthorRecord(
            int AuthorId, string Name, DateOnly? BirthDate = null, DateOnly? DeathDate = null,
            string? Biography = null, string? SourceUrl = null);

        private sealed record BookRecord(
            int BookId, string Name, DateTime OriginalReleaseDate, int Pages, int PublisherId,
            string? Edition = null, string? SourceUrl = null, string? Series = null, int? VolumeNumber = null);

        private sealed record PublisherRecord(int PublisherId, string Name);
        private sealed record RoleRecord(int RoleId, string AuthorRole);
        private sealed record BookAuthorRecord(int BookAuthorId, int BookId, int AuthorId, int RoleId);
        private sealed record Contribution(string Name, string Role);
    }
}
