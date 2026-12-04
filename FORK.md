# About this fork

This is a fork of [pennydreadful/bookshelf](https://github.com/pennydreadful/bookshelf).
It follows upstream `develop` and adds a few small features. Each feature is
written so it can be offered upstream on its own.

## What differs from upstream

### Build and image (fork only)

- CI (`.github/workflows/build.yml`) publishes one image,
  `ghcr.io/murphy360/bookshelf:softcover`, for `linux/amd64` only, on pushes to
  `develop`. Tags: `softcover`, `softcover-v<version>` and
  `softcover-v<version>.<run>`.
- The image is the upstream `softcover` variant with the same settings:
  Goodreads metadata from `https://api.bookinfo.pro` (the Dockerfile default),
  `HARDCOVER` unset. It stays compatible with existing Readarr and Bookshelf
  softcover databases.
- No `hardcover` image and no `arm64` build. Use upstream's images for those.
- Tests in `NzbDrone.Core.Test.MetadataSource` call the live metadata server
  and fail when it rate-limits CI. They are still reported, but only other
  failed tests stop the image from being published.
- Pushes that change only `.github/` do not trigger CI (upstream's rule); run
  the workflow by hand (Actions, CI, Run workflow) after such a change.
- Runs for the same branch never overlap: a push to `develop` waits for the
  run before it, so images are published in merge order. Pull request runs
  are replaced by newer pushes instead.
- These changes are fork-only commits. They are never offered upstream.

### Features

Listed here as they land, newest last. Where each one stands upstream is in
[UPSTREAM.md](UPSTREAM.md).

- **Edition languages that list alternative names** (`Dutch; Flemish`,
  `Catalan; Valencian` and similar) map to their ISO 639-3 code instead of
  passing as "no language"; an unmapped non-empty language no longer passes a
  profile's `null` entry. Intended for upstream.
- **`languages` on books**: `GET /api/v1/book` returns the distinct languages of
  each book's editions. No migration. Intended for upstream.
- **Guess edition language** (Settings, Metadata, off by default): for editions
  whose metadata names no language, guess it from the title and description
  when the author is refreshed. A small word-list and script check, no
  dependencies; it leaves the language empty when unsure. Turning it off
  clears the guesses at the next refresh. Fork only for now.
- **Language aliases**: labels the ISO tables do not list map through
  `src/NzbDrone.Core/Books/Calibre/Languages/language_aliases.json`: retired
  codes (`iw`, `in`, `ji`, `mo`, `jw`), regional and informal names
  (`English (United States)`, `American English`, `Farsi`, `Flemish`), and
  lists such as `English, Spanish` (the first language known). See
  [Language aliases](#language-aliases). Intended for upstream.
- **Unrecognised edition languages health check** (System, Status, a notice):
  lists edition language labels that map to no code, with the number of
  editions, from the Editions table and from editions the profile dropped
  since start-up. Intended for upstream.
- **Language aliases setting** (Settings, Metadata, Edition Language, shown
  with advanced settings): `label = code` lines applied on top of
  `language_aliases.json`, stored in the Config table and returned as
  `languageAliases` by `/api/v1/config/metadataprovider`. Intended for
  upstream.
- **Audiobook ASIN**: audio files give identification an ASIN, from tags (MP4
  freeform `AUDIBLE_ASIN` or `ASIN`, ID3 `TXXX`, Xiph, APE) or else from a
  bracketed ASIN in the file or folder name (`Title [B0036NQ9Z8]`, Libation's
  naming). Identification then searches by ASIN first, which costs a few
  metadata requests instead of a full author and title search, and falls back
  to that search when the ASIN finds nothing. For audio files an ASIN that
  differs from the edition's counts as weak evidence only. Intended for
  upstream.
- **"Never" rescan after refresh covers new authors**: with Settings, Media
  Management, Rescan Author Folder after Refresh set to Never, adding an
  author no longer rescans every root folder. Upstream forces that rescan for
  each new author, and in a library of one folder per book it searches the
  metadata source again for every unmatched file. Downloads still import as
  before. "Always" and "After Manual Refresh" are unchanged. Intended for
  upstream.
- **Duplicate cached metadata responses** no longer fail every lookup of
  that URL. Two requests for the same URL that finish together could each
  store a row in the `HttpResponse` table (cache.db); every later search or
  author add that touched it then failed with "Sequence contains more than
  one element". The lookup keeps the newest row, removes the others and logs
  a warning, and a fresh response is stored under a lock after looking the
  row up again. No migration. Intended for upstream (#73).
- **A book with no monitored edition no longer aborts a library scan**
  (upstream PR #186 by 4o66, carried): the import logs it and skips that
  book's imported event; the files still import. Not ours; dropped when
  upstream merges it.
- **Downloads import into the book they were grabbed for, and an upgrade
  replaces old files once**: a tracked download grabbed for exactly one book
  of the author is identified against that book only, so a series volume
  whose edition shares a title with another book (Hardcover's "The Dark
  Tower") is no longer filed under the wrong one. An upgrade forgets the
  files it replaced, so the later parts of a multi-file import no longer
  delete them again (they deleted the parts just imported under the same
  names). No migration. Intended for upstream.
- **A library rescan keeps a file on the book an import linked it to**: when
  a rescan matches a file to another book than the one it is linked to, and
  the link was made by an import of a grabbed download (history with a
  download id) or by a manual import, the link is kept and nothing moves
  (an info log line). If the file's tags clearly name the other book (an
  ISBN or ASIN of its editions, or title and author that match it and not
  the linked book), the link is still kept, with a warning in the log and in
  System, Status until restart. Links with no import behind them change as
  before, with a log line. Manual imports of files already in the library
  now write a "Book File Imported" history entry so the rescan can see them.
  No migration. Fork only for now.
- **A library rescan updates a linked file in place when only its tags,
  size or modified time changed**: when a rescan matches a changed file to
  the book its book file record is already linked to (same path), the
  record is updated (size, modified, media info, quality) and nothing is
  imported: no new record or id, no delete of old files, no tag write,
  rename or "imported" history (an info log line). Upstream re-imports such
  a file, which deletes and re-adds every record of the book whenever
  another tool fills in a tag. New files, matches to another book (see the
  entry above) and downloads import as before. No migration. Fork only for
  now.

## Language aliases

Edition languages come from the metadata source as free text. Bookshelf maps
them to ISO 639-3 codes, which is what metadata profiles compare. It tries, in
order:

1. the whole label as an alias, code (`en`, `eng`, `en-US`) or ISO name
   (`Dutch`, `Greek, Modern (1453-)`);
2. the label without a trailing region in brackets or trailing dots
   (`English (United States)`, `eng.`), the inverted form
   (`Bokmål, Norwegian`) and a regional adjective (`American English`);
3. each name of a `;` list (`Dutch; Flemish`);
4. each language of a `,` or ` and ` list (`English, Spanish`).

A label none of these map is a language Bookshelf does not know: a profile
that lists languages drops that edition, even if it allows `null` (no
language).

System, Status lists such labels ("Unrecognised edition languages") with the
number of editions: those stored, plus those a profile dropped since
Bookshelf started (kept in memory only). The check runs on the health check
schedule, after an author refresh or delete, and after settings are saved.

To map such a label on one install, use Settings, Metadata, Language Aliases
(shown with advanced settings): one `label = code` per line, for example

    português = por
    brezhoneg = bre

The code must be an ISO 639-3 code from `by3.json`; labels are matched in
lower case; blank lines, lines starting with `#` and invalid lines are
ignored (and logged). These lines take precedence over every other mapping,
built-in names included. Saving the settings applies them at once and
re-runs the health check; editions already dropped come back at the next
author refresh.

To map a label for everyone, add a line to `language_aliases.json`: the
label in lower case, then an ISO 639-3 code from `by3.json`. A test checks
that every alias maps to a known code. Please offer new aliases upstream.

## Keeping in step with upstream

Upstream changes come in by merge, never by rebase, so published history is
never rewritten:

    git remote add upstream https://github.com/pennydreadful/bookshelf.git   # once
    git fetch upstream
    git checkout develop
    git merge upstream/develop
    git push origin develop

If the workflow file conflicts, keep the fork's single softcover amd64 image
and take upstream's other changes.

## Branches

- `develop`: upstream `develop` plus this fork's features. The image is built
  from here.
- One branch per feature (for example `fix/...` or `feat/...`), based on
  `develop`, merged into `develop` by pull request within the fork. To offer a
  feature upstream, branch from `upstream/develop` and cherry-pick only that
  feature's commits, so the fork-only CI commit is left out.

## Database

Features avoid database migrations where they can, so the fork image and the
upstream image can be swapped on the same database. Back up the config folder
(it holds the database) before changing images either way.
