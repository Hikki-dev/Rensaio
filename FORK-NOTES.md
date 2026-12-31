# What this fork changes

Based on maxpiva/Rensaio at 0b647ef (itself the maintained successor of the archived oae/kaizoku). Same GPL-3.0 licence.

What is changed, all in RensaioBackend:
1. Services/Series/DiskChapterScanner.cs (new) and AddSeriesAsync: chapters already in the series folder count as downloaded when a series is added. They are never fetched again, gaps are still filled.
1b. Services/Series/ChapterNameParser.cs: the file-name reader, with a check in tools/tests/ParserCheck (`dotnet run`).
2. Services/Downloads/DownloadsExtensions.cs: a permanent source also skips chapters any other source already holds, so a chapter comes from one site only.
3. Services/Downloads/DownloadCommandService.cs: QueueChapterDownloadsAsync skips a chapter another source is already downloading; RescheduleDownloadAsync fails over to the next healthy source that lists the chapter (TryFailoverAsync, ChapterDownload.TriedProviders) instead of retrying a dead one for hours.
4d. Services/Downloads/ChapterFilter.cs (new) and DownloadsExtensions.cs: only real chapters are downloaded (a fraction next to its whole chapter is skipped, parts of a chapter with no whole one are kept, no bonus/extra/one-shot/volume names). RENSAIO_ALLOW_FRACTIONAL_CHAPTERS=true allows x.5 chapters. Checked in tools/tests/ParserCheck.
4c. Services/Background/JobQueueHostedService.cs: a download job that runs longer than 45 minutes is stopped, counted as failed and retried, so one hung site cannot hold every download slot for ever.
4b. Services/Downloads/GapRepair.cs (new) and DownloadsExtensions.cs: chapters missing between the lowest and highest one you own (and not on disk) are fetched, up to 25 per run. Pure rule, checked in tools/tests/ParserCheck.
4. Services/Series/SeriesCommandService.cs UpdateSourceAsync: a source that fails 15 titles in a row stops the pass (it used to retry tens of thousands of titles).

5. `CategorizedFolders` is off by default (`appsettings.json`, `EditableSettingsDto.cs`): every series is saved straight in the library folder (`/series/<Title>`) instead of in `Manga/`, `Manhwa/` subfolders, so a new install has one manga folder. Existing libraries keep what their settings say.

tools/kaizoku_smart_add.py: add a series from the best source, from the command line.

Image: ghcr.io/hikki-dev/rensaio:latest (amd64 and arm64), built by .github/workflows/image.yml on every change to the app.
Run it like the upstream image, for example:

  docker run -d --name kaizoku -p 9833:9833 -e PUID=1000 -e PGID=1000 -v /path/config:/config -v /path/manga:/series ghcr.io/hikki-dev/rensaio:latest

From the original Kaizoku 2.0 image: stop it, back up the config folder, and start this image on the same folders. The database is migrated on first start.

Keeping up with the original: a workflow (.github/workflows/upstream-sync.yml) runs every Monday, merges maxpiva/Rensaio main into a branch and opens a pull request if it merges cleanly and the chapter checks pass, or an issue if not. By hand: git fetch upstream main && git merge upstream/main.

## Extension list refresh

When an extension repository serves the older list format, the reader's second attempt started from the wrong place in the file and the refresh failed. The file is now read into memory and rewound between attempts (`Mihon.ExtensionsBridge.Core/Services/RepositoryDownloader.cs`).

## Extra library folders

Settings, Extra libraries: add names such as `Manga 18+` or `Comics`. Each is a folder next to the main storage folder (so the container must mount the parent, for example `-v /mnt/Expansion:/library` with `StorageFolder=/library/Manga`). The Add Series dialog and the series Edit dialog get a Library picker. A series in an extra library keeps the absolute path of its folder; one in the main library keeps a relative path as before. Moving between libraries is a rename on the same mount, never a copy. Only the main folder and the listed libraries are accepted (no `..`, no other folder), checked in `Services/Series/StorageLibraries.cs` and covered by `tools/tests/ParserCheck`. Point one Komga library at each folder.

## Metadata for Komga

Every chapter's ComicInfo.xml now has the series summary, genres, the reading direction (`Manga`: right to left for manga, left to right for manhwa and manhua) and an age rating from the genres (`Adults Only 18+`, `Mature 17+`). Each series folder gets a `cover.jpg` and a Mylar `series.json` (title, summary, status, age rating) when they are missing, after a download or when the series is saved. Nothing existing is replaced. The rules are in `Services/Helpers/ComicMetadata.cs` and checked by `tools/tests/ParserCheck`. The "update all titles" action rewrites older chapters' ComicInfo.xml with the new fields.

## Newer (1.6) Keiyoushi extensions

The shrinker used by extension builds removes trivial constructors, including those of parent classes. The converter now
adds any constructor that is called but missing (`DexNewInstanceCorrector.PlanMissingConstructors`). Without this, 1.6
extensions fail with `NoSuchMethodError: ….<init>()V`. The converter version was raised, so installed extensions are converted again at startup.

## Page images refused with 403

Some image hosts want the site as `Referer` and not every extension sends it. A refused page is retried once with it.

## One chapter, one file

- A source whose download already failed no longer stops another source from queueing the same chapter.
- A queued job is dropped if another source got the chapter while it waited (a permanent source still replaces a temporary one).
- Sites number differently: with 12 on disk, another site's 12.1 and 12.2 are not new chapters, and the other way round.

## Checks

`dotnet run --project tools/tests/ParserCheck`, `dotnet run --project tools/tests/BridgeCheck`, `dotnet test RensaioBackend.Tests`
(the image build runs all three).

## Extension version choice

Picking a version or auto-update for an extension was applied to a copy and never saved. It is saved now.
