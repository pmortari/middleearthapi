# Middle Earth API

The main purpose of this project is to make information about Middle-earth available through an API. It’s a world I’ve grown to love and admire.

It’s also a place for me to share different ways of solving problems with the people I work with every day. And it’s a sandbox, in a slightly broader sense. I want room to experiment and work at my own pace. I’m not aiming for the perfect solution to every problem up front. I’ll revisit those decisions when the time feels right, whether that’s soon or much later.

This project is still a work in progress. I plan to add more use cases over time and refactor parts of the code as I go. I’m still figuring out where it’ll end up, especially when it comes to the architecture. One thing’s for sure, though: it’s going to be an unexpected party.

## Prerequisites

.NET 10 SDK

## What is included

A read-only catalog of authors, books, publishers, films, characters, places, and events. The API loads the versioned JSON files once at startup and serves requests from memory. It runs without a database or an external data service.

| Lists | Details |
| --- | --- |
| `GET /Author` | `GET /Author/{id}` |
| `GET /Book` | `GET /Book/{id}` |
| `GET /Publisher` | `GET /Publisher/{id}` |
| `GET /Film` | `GET /Film/{id}` |
| `GET /Character` | `GET /Character/{id}` |
| `GET /Place` | `GET /Place/{id}` |
| `GET /Event` | `GET /Event/{id}` |

Detail endpoints return `404` for unknown IDs. Author details include biographical information where available. Book details include the publisher, edition, reference, and contributor credits. All twelve volumes of *The History of Middle-earth* have `series` and `volumeNumber` fields in the list and detail responses. Film records include the director, original release year, filmographic reference, and a `sourceBookId` that can be followed with `GET /Book/{id}`.

Start with `GET /Event/1` to explore Wulf's invasion of Rohan. Follow its `characterIds` to Helm Hammerhand, Wulf, and Fréaláf, and its `placeId` to Rohan. The event cites Appendix A of *The Return of the King* through `source.bookId` and `source.section`. Its `filmIds` link points to *The War of the Rohirrim*.

The catalog also covers the Fall of Gondolin (`/Event/3`), the Downfall of Númenor (`/Event/4`), the Battle of Five Armies (`/Event/6`), and the destruction of the One Ring (`/Event/7`). Each record provides a supporting reference in `source.url`. An empty `filmIds` array means there is no film linked to that record in the catalog.

For *The Lord of the Rings*, explore the nine members of the Fellowship through their departure from Rivendell (`/Event/9`), the defence of the Hornburg (`/Event/12`), or the Battle of the Pelennor Fields (`/Event/16`). Literary citations and film links can point to different installments. Shelob's attack (`/Event/15`) cites *The Two Towers* and links to Peter Jackson's *The Return of the King*.

Further episodes include the meeting with Strider in Bree (`/Event/20`), the passage through the Dead Marshes (`/Event/26`), and the siege of Minas Tirith (`/Event/30`). Event descriptions and participants follow the cited text. At the Ford of Bruinen (`/Event/22`), that means Glorfindel, while the linked film gives Arwen the role. Tom Bombadil's rescue in the Old Forest (`/Event/19`) and the Scouring of the Shire (`/Event/34`) have literary citations and empty `filmIds` arrays.

The catalogue follows the One Ring from the Last Alliance (`/Event/36`) through Isildur's death (`/Event/37`) and Déagol's discovery (`/Event/38`). The approximate year of Déagol's discovery appears in the description. The books place Pippin's encounter with the palantír at Dol Baran (`/Event/46`), while the film sets it at Edoras. The parley at the Black Gate (`/Event/48`) and the Houses of Healing (`/Event/49`) link to scenes in the extended edition of *The Return of the King*.

The departure of Boromir (`/Event/57`) cites *The Two Towers* and links to the film *The Fellowship of the Ring*. Other records follow the campaign from Pelargir (`/Event/60`) to the Harlond (`/Event/67`), and the northern fighting at Dale (`/Event/63`). Dol Guldur has separate events for the White Council's attack in 2941 (`/Event/64`) and the fall of the fortress in 3019 (`/Event/65`). Only the earlier attack links to *The Hobbit: The Battle of the Five Armies*.

Explore the First Age through Beren and Lúthien's quest (`/Event/68`–`/Event/72`) and Eärendil and Elwing's voyage (`/Event/73`). Second Age records cover the founding of Númenor (`/Event/74`) and the forging of the One and the Three (`/Event/77` and `/Event/78`). Appendix B gives approximate years for the two forging events, so the descriptions carry the dates.

Episodes from *The Hobbit* include Bilbo's discovery of the Ring (`/Event/80`), the stay with Beorn (`/Event/81`), and the escape in barrels (`/Event/83`). The Battle of Azanulbizar (`/Event/84`) follows Appendix A, where Dáin kills Azog. In the linked film *An Unexpected Journey*, Thorin wounds Azog and he survives.

Follow the hobbits from Gildor's camp in the Woody End (`/Event/86`) to Bree (`/Event/89`) and the Fellowship's departure from Lórien (`/Event/94`). The Entmoot (`/Event/96`) follows the decision in *The Two Towers*. In the film, the Ents initially refuse to march. The parley at Orthanc (`/Event/99`) cites *The Two Towers* and links to the extended edition of *The Return of the King*.

The defence of Gondor includes the companies arriving from its southern fiefs (`/Event/101`) and the breach of the Rammas Echor (`/Event/102`). Later events record Théoden's burial (`/Event/103`), Aragorn's discovery of the White Tree sapling (`/Event/108`), and his wedding to Arwen (`/Event/109`).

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

Use `YYYY-MM-DD` for life dates and first publication dates. Publisher and page count describe the edition selected for each book. Keep source URLs in the corresponding JSON records. For a film, `sourceBookId` identifies the principal corresponding book. Use `additionalSourceBookIds` for other volumes drawn on by the film and `sourceSection` for a specific part of the principal book.

For characters, places, and events, use `source` for the literary citation and `filmIds` for related adaptations. Use `placeId` for an associated place and `characterIds` for the catalogued participants in an event. Event years are relative to the named `age`. Omit years that the source cannot establish.

*Unfinished Tales* uses the [Open British National Bibliography](https://obnb.uk/p10022495-unfinished-tales-of-numenor-and-middle-earth) for the first UK edition's pagination and the [Tolkien Books Database](https://books.digitaltolkien.com/first-published/) for the original publication day.

For *The History of Middle-earth*, the [chronological bibliography](https://forodrim.org/bibliography/tbchron.html) supplies edition and pagination details. The [Tolkien Books Database](https://books.digitaltolkien.com/first-published/) supplies the exact dates used for volumes 8, 11, and 12. The two sources differ on the release months of volumes 8 and 11.

The [British Film Institute](https://www.bfi.org.uk/lists/10-great-animated-fantasy-films) identifies the two early *Lord of the Rings* volumes as the basis for Ralph Bakshi's adaptation. The [interview with producer Philippa Boyens](https://www.theonering.net/torwp/2022/06/28/113412-exclusive-philippa-boyens-talks-the-war-of-the-rohrrim-with-theonering-net/) documents the use of Appendix A for *The War of the Rohirrim*.
