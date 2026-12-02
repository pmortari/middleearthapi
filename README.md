# Middle Earth API

The purpose of this project is, primarily, to provide information from the Middle Earth: a universe I learned to love and admire. All of this, as an API. 

Besides that, to me, it's a way to demonstrate how to handle a few approaches to people that I interact in a daily basis, as well as a sandbox that goes beyond the classical... sandbox. My idea in here, specially when I mention that this project, at the end of the day, is a sandbox, is to make it clear that I won't go crazy in best practices, best solutions for an specific scenario, etc., this is something that I am going to work at my own pace and when the right situations come up, which may be soon or may be in the future. 

This project is not complete by now, but I plan to include more and more scenarios from time to time. By doing that, eventually I'll refactor a bunch of the code that was in place, so I really consider this as a work in progress which is not fully defined yet (specially regarding its architecture) how is going to end, but definetely is going to be an unexpected party.

## Prerequisites

.NET 10 SDK

## What is included

A read-only catalog of authors, books, and publishers. The API loads the versioned JSON files once at startup and serves requests from memory. It runs without a database or an external data service.

| Lists | Details |
| --- | --- |
| `GET /Author` | `GET /Author/{id}` |
| `GET /Book` | `GET /Book/{id}` |
| `GET /Publisher` | `GET /Publisher/{id}` |

Detail endpoints return `404` for unknown IDs. Book details include the publisher and each contributor's role.

## How to use

```sh
dotnet run --project src/MiddleEarthAPI
dotnet test MiddleEarthAPI.sln
```

Open `https://localhost:5001/swagger` with the default project launch profile. You can query `GET /Book/1` for *The Silmarillion*.

To build a release that includes the catalog and OpenAPI documentation:

```sh
dotnet publish src/MiddleEarthAPI -c Release -o ./publish
dotnet ./publish/MiddleEarthAPI.dll
```

Keep the contents of the published directory together. The application finds `Data/Records` relative to the published binaries, so it can start from any working directory.

## Contributing catalog data

Edit the files in [Data/Records](src/MiddleEarthAPI/Data/Records) and run the tests. Use a new positive integer ID for each record and keep existing IDs stable. In `bookAuthors.json`, reference the book, author, and role IDs from their respective files. Each book must reference an existing publisher. The application reports malformed records, duplicate IDs, and missing references at startup. Restart the API to load changes.

Use `YYYY-MM-DD` for the work's first publication date. Publisher and page count describe the edition selected for the entry. Add a bibliographic source here when adding a book.

| Book | Edition represented | Source |
| --- | --- | --- |
| *The Silmarillion* | First UK edition, 1977 | [Chronological bibliography](https://forodrim.org/bibliography/tbchron.html) |
| *The Hobbit* | First UK edition, first impression, 1937 | [Tolkien Library edition guide](https://tolkienlibrary.com/hobbit-editions) |
| *The Fellowship of the Ring* | First UK edition, 1954 | [Chronological bibliography](https://forodrim.org/bibliography/tbchron.html) |
