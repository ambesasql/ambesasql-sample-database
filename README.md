# DrUalcman Enterprises sample database, for AmbesaSQL®

A complete sample database, with plenty of realistic data, of a fictitious company: **DrUalcman Enterprises**. Restore it and try every feature of
AmbesaSQL® on data that looks like the real thing, in one copy for each edition: each copy holds everything of the edition before it and adds what its
own edition unlocks.

## The company

DrUalcman Enterprises sells judo equipment, online and in shops in several cities of Europe, to athletes, clubs and tournament organisers: white and
blue judogis with their sizes and weights, belts of every grade, training wear, tatamis and mats for clubs and for home, protections and refereeing
equipment. It also sponsors tournaments, with entries by weight and age category. The company, its customers, clubs and products are invented; the
cities and their coordinates are real.

## The editions

| Edition | Databases | What it shows |
|---|---|---|
| AmbesaSQL® Community | `DrUalcman` | Everything that is free: `PASSWORD`, triggers, `NOTIFY` and `LISTEN`, views, routines, indexes, full-text search, JSON, lists, vectors and geography, in one database. No license needed. |
| AmbesaSQL® Remanso | `Store` and `Warehouse` | Queries between the two databases (`database.table`) and jobs (`CREATE JOB`). |
| AmbesaSQL® Marea | `Store` and `Warehouse` | Row expiry (`TTL`) and events between the two databases. |
| AmbesaSQL® Pleamar | `Store` and `Warehouse`, and `Headquarters` on a second server | Encryption and events from another server. |

AmbesaSQL® Developer runs the copy of Marea and the encryption of Pleamar, embedded. Each paid copy needs its edition, and its trial is enough to
try it.

## Download it

Every copy is downloaded from the official web, `https://ambesasql.com/download/files/DrUalcman-<Edition>-<Database>.zip`; for instance,
`https://ambesasql.com/download/files/DrUalcman-Community-DrUalcman.zip`. The site of this repository (`site/`) lists every copy with its size and
SHA-256, says which edition it needs and links to its trial, and explains how to restore it with `RESTORE DATABASE` in the embedded engine, in
AmbesaSQL® Server and in AmbesaSQL® Portunus.

Or let the sample program restore it.

## The sample program

`src/DrUalcman.SampleDatabase.Showcase` is a desktop program (Avalonia, for Windows, Linux and macOS, in English) that restores the copy you
downloaded, knows which copy it is by its catalog and shows what that copy brings while the engine works: `LISTEN` and a simulator of orders, a few
reads, the jobs with their log and `EXPLAIN JOB`, the events going from `Store` to `Warehouse` and back, the row expiry, the encrypted tables with the
password of `Store`, and `Headquarters` on a second server. It is not a manager: every action shows the SQL it runs, ready to copy. The page
`site/program.html` of the site tells it screen by screen, with a screenshot of each one.

```
dotnet run --project src/DrUalcman.SampleDatabase.Showcase
```

What it needs:

- The .NET 11 SDK, and the `.zip` files of the copy, downloaded from the official web: the program does not download anything.
- For a paid copy, its edition: the license or its trial. With the engine inside the program, the bar at the bottom installs it with
  `ALTER SYSTEM SET LICENSE = @license`, from the `.ambesalic` file (**Install a license file...**) or written (**Write the license...**: the license
  as it arrived, or the whole statement).
- For the mode **Connect to AmbesaSQL® Server**, an AmbesaSQL® Server with the license of the copy already installed: against a server the program
  installs no license, and its bar says how to install it there. As `dominus`, the program restores the copy on the server, with the folder of the
  files as the server sees it; any other user sees the copy already restored. The screen **Headquarters** needs the copy of Pleamar on a server and
  a second AmbesaSQL® Server, both with Pleamar.

With the engine inside the program (**Use the engine in this program**), the start page chooses where it keeps the copies: on disk, in a folder of
your user data (`RESTORE ... LOCATION`), or in memory, writing nothing of the copy to your drive and losing it when the program closes. The jobs, the
row expiry and the events of the copy only run while the program is open.

## Every password of the sample

| To | Password | Where it is written |
|---|---|---|
| Connect to the embedded engine (also in the sample program) | None | The embedded engine has no users: the application opens it. |
| Connect to AmbesaSQL® Server | The password of `dominus` that **you** chose when you installed the server (`AmbesaSql.Server setup`) | `ambesasql -U dominus`, AmbesaSQL® Portunus or the sample program. The copies bring no users: users belong to the server. |
| Read the encrypted tables of `Store` (AmbesaSQL® Pleamar) | `DrUalcman-Judo-Sample-2026` | `USE Store PASSWORD '...'` or `ALTER DATABASE Store OPEN KEY '...'`, in each session; the sample program asks for it in **This copy**. |
| The links of `Headquarters` to `Store` (AmbesaSQL® Pleamar) | `Judo-Daily-Sales-Link-2026` and `Judo-Tournament-Entries-Link-2026` | Nothing to type: they are in `sql/pleamar/Store.Server.sql` and in the links of the copy of `Headquarters`. |
| The accounts of the web shop (`PASSWORD`) | `judo-` and the number of the account, for instance `judo-3` | `PASSWORD_MATCHES(Secret, 'judo-3', 'PBKDF2')`, in every edition. |

They are public because this is a sample; the site has the same table in its import guide.

## The site

`site/` is <https://sample.ambesasql.com>, published as it is: plain HTML, without JavaScript. The English pages are at the root and
the Spanish ones in `/es/`. It needs nothing from any other repository.

| What | Where |
|---|---|
| The pages, one per language | `site/*.html` and `site/es/*.html` |
| The only script: an English page opens in Spanish when the browser is in Spanish, unless the visitor comes from one of our sites, where the language is already chosen. It stores nothing | `site/js/language.js`; each English page says its Spanish one in `data-spanish` |
| The header, the help block and the footer, the same in every page | In the home page of each language, `site/index.html` and `site/es/index.html`; the argument `shell` copies them to the others, and gives each heading its anchor, the same in both languages |
| The addresses of the other sites, the headers and the 404 page | `site/staticwebapp.config.json`; the pages link to `/to/ambesasql/...`, `/to/docs/...` and the like. Azure limits this file to 20 KB |
| Every page in Markdown, one file per language, at `/ai/pages-en.md` and `/ai/pages-es.md`. The search of ambesasql.com and the MCP server read them | Not in the repository: the publication writes them from the pages of `sitemap.xml`, with the argument `markdown <folder of the site>` of the program below |
| The program that shows the site on your machine | `src/DrUalcman.SampleDatabase.LocalSite` |
| Its tests: links, pairs of languages, header and footer, configuration | `tests/DrUalcman.SampleDatabase.LocalSite.Tests` |

To see it at `https://localhost:7174`, with the same addresses, redirects and headers as when it is published:

```
dotnet run --project src/DrUalcman.SampleDatabase.LocalSite
```

After changing the header, the help block or the footer of a home page (a test fails until you do; `404.html` is changed by hand):

```
dotnet run --project src/DrUalcman.SampleDatabase.LocalSite -- shell
```

The tests of the site. Those of the category `Browser` need Microsoft Edge:

```
dotnet test tests/DrUalcman.SampleDatabase.LocalSite.Tests
```

Each push to the main branch that changes `site/` publishes that folder, with its Markdown, in Azure Static Web Apps (`.github/workflows/publish.yml`).
The repository needs the secret `AZURE_STATIC_WEB_APPS_API_TOKEN_THANKFUL_SMOKE_02E59C210`, the deployment token of the Static Web App.

## Build it

The copies are built by the generator in `src/`, a .NET console that creates each database with the schema in `sql/<edition>/` and data generated
from a fixed seed, so that every run gives the same data:

```
dotnet run --project src/DrUalcman.SampleDatabase.Generator -- --edition community|remanso|marea|pleamar [--license <file.ambesalic>] [--scale small|full]
```

Without `--license` it builds Community. `build-downloads.ps1` builds every edition whose license it is given (`-RemansoLicense`, `-MareaLicense`,
`-PleamarLicense`), writes `artifacts/downloads/manifest.json` with the size and SHA-256 of each copy, and writes those values into the downloads pages
of the site; with `-SkipBuild` it only writes the manifest and the pages. The databases are built in `artifacts/build/<edition>/` and the copies are written to
`artifacts/downloads/<edition>/`, both outside git. The packages of the engine come from NuGet.

A `full` build takes about one hour for each edition, almost all of it writing the data (each row is a file; the passwords of the 4,150
accounts alone take about 19 minutes), and the whole of `build-downloads.ps1` with the three licenses about 4 hours and 40 minutes, with the
antivirus off; writing the copies takes one or two minutes for each database. `small` takes a few minutes. The copy of
Pleamar holds `Store` with the password of its encrypted tables, and its links to `Headquarters` wait for a server: after restoring `Store` in
AmbesaSQL® Server, run `sql/pleamar/Store.Server.sql`, which gives its events to the server of `Headquarters`. The import guide of the site tells the
rest.

The tests in `tests/` build the `small` copies and run every example query on them, once restored:

```
dotnet test tests/DrUalcman.SampleDatabase.Generator.Tests
```

The tests of a paid edition run only when its license is in `DRUALCMAN_REMANSO_LICENSE`, `DRUALCMAN_MAREA_LICENSE` or `DRUALCMAN_PLEAMAR_LICENSE`
(the path of the `.ambesalic` file); without it they are skipped.

With `DRUALCMAN_DOWNLOADS_FOLDER`, the folder of the finished copies (`artifacts/downloads`), nothing is built: the same test restores those
copies and runs every example query on them, also the ones that write. `build-downloads.ps1` does it before it writes the SHA-256, also with
`-SkipBuild`:

```
dotnet test tests/DrUalcman.SampleDatabase.Generator.Tests --filter "FullyQualifiedName~EveryExampleQueryGivesItsResult"
```

The tests of the sample program build the same `small` copies and drive the program with `Avalonia.Headless`, with the engine inside on disk and in
memory, checking that no statement gives a warning and that Avalonia writes none:

```
dotnet test tests/DrUalcman.SampleDatabase.Showcase.Tests
```

They take the same license variables. The tests of the server mode also need the AmbesaSQL® Server of the tests, both with the license of Pleamar,
and are skipped without them:

| Variable | Value |
|---|---|
| `DRUALCMAN_SERVER` | `host:port` of the server of `Store`, for instance `localhost:7161` |
| `DRUALCMAN_SERVER_PASSWORD` | The password of `dominus` on that server |
| `DRUALCMAN_SECOND_SERVER` | `host:port` of the server of `Headquarters`, whose `ServerName` is `headquarters` |
| `DRUALCMAN_SECOND_SERVER_PASSWORD` | The password of `dominus` on that server |

Each server is prepared with `AmbesaSql.Server setup`, with its own certificate (`--own-certificate`) and the license of Pleamar; the tests trust
its certificate by its fingerprint. The tests restore the copy on them, dropping what is there.

`SiteScreenshotsTests` writes the screenshots of `site/images/program/` when `DRUALCMAN_SCREENSHOTS_FOLDER` names that folder, with the license of
Pleamar (and, for **Headquarters**, the two servers). It uses `C:\DrUalcman Downloads` and `C:\DrUalcman Sample Database` (on the drive of the
system) so that no folder of your user shows, and removes them at the end.

## License

See [LICENSE.md](LICENSE.md) and [EULA.txt](EULA.txt).

© Sergi Ortiz Gómez.
