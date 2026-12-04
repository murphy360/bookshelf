# Upstream ledger

Fork of [pennydreadful/bookshelf](https://github.com/pennydreadful/bookshelf). Patches this fork carries and where each one stands upstream. The process is the owner's `upstream-fix` skill. The daily "Upstream PR watcher" reads this file. Feature details are in [FORK.md](FORK.md).

- **Upstream default branch:** `develop`
- **Carry branch (image built from it):** `develop` (upstream comes in by merge, never rebase)
- **Tracking issue:** murphy360/tome#149
- **Upstream rules:** no CONTRIBUTING file. CLA: `CLA.md` (Readarr individual CLA, inherited); no CLA bot seen on PRs. AI policy: none found. PR template: none.
- **Upstream activity (checked 2026-11-28):** last commit 2026-09-11; last merges 2026-09-10; 9 other PRs open with no response (oldest 2026-09-21). Expect a long wait. Do not nudge.
- **Test command (Docker, from the repo root):** `docker run --rm -v $PWD:/src -w /src mcr.microsoft.com/dotnet/sdk:6.0 dotnet test src/NzbDrone.Core.Test/Readarr.Core.Test.csproj -p:RuntimeIdentifier= --filter <fixtures>` (language fixtures: `CanonicalizeLanguageFixture`, `MetadataProfileServiceFixture`; ASIN fixtures: `AsinParserFixture`, `AggregateAsinFromPathFixture`, `AudioTagServiceFixture`, `CandidateServiceFixture`, `DistanceCalculatorFixture`). Then give files back to uid 1000.
- **Released means:** no GitHub releases upstream. A fix is released once upstream's `ghcr.io/pennydreadful/bookshelf:softcover` image is built from a `develop` commit that contains the merge.
- **Rollback:** `ghcr.io/pennydreadful/bookshelf:softcover` plus a config folder backup (dontpanic keeps one per change).

## Patches

| Patch | Fork branch / PR | Upstream issue | Upstream PR | Offer branch | Status | Drop when |
|---|---|---|---|---|---|---|
| A. Language names, aliases, unknown language is not `null` | `fix/language-mapping` (#2, #5) | #52 (related) | #203 | `offer/language-mapping` | offered | released upstream |
| B. `languages` on books in the API | (#2) | none | none | `offer/book-languages` | queued | released upstream |
| C. Unrecognised edition languages health check | (#6) | none | none | `offer/unrecognised-language-health-check` | queued | released upstream |
| D. Language aliases setting | (#7) | none | none | `offer/language-alias-setting` | queued | released upstream |
| E. Audiobook ASIN from tags and folder names | `feat/audiobook-asin` | none | none | `offer/audiobook-asin` | queued | released upstream |
| F. "Never" rescan after refresh also for new authors | `fix/never-rescan-new-author` | none | none | none | local | released upstream |
| Guess edition language (off by default) | `feat/guess-edition-language` (#3) | none | none | none | local | upstream has an equivalent |
| G. Duplicate cached metadata responses no longer fail every lookup of that URL | `fix/tolerate-duplicate-http-cache` | #73 (closed) | none | `offer/tolerate-duplicate-metadata` | queued | released upstream |
| H. Import into the grabbed book; upgrade replaces old files once | `fix/import-grabbed-book-and-upgrade-once` | none | none | none | local | released upstream |
| I. A library rescan keeps a file on the book an import linked it to | `fix/rescan-keeps-imported-link` | none | none | none | local | released upstream |
| J. A library rescan updates a file already linked to the matched book in place, no re-import | `fix/rescan-updates-linked-file-in-place` | none | none | none | local | released upstream |
| Import: a book with no monitored edition no longer aborts the library scan (by 4o66) | `carry/upstream-186` (#14) | none | #186 (not ours) | none | carried | upstream merges #186 |

Offer order: B, C, D, E and G each wait for a maintainer response on the open PR (one open PR at a time). Draft texts: `~/Software/bookshelf-upstream-pr-*.md` on dontpanic.

## Fork-only commits

Never offered upstream.

- CI that publishes one `ghcr.io/murphy360/bookshelf:softcover` amd64 image (#4, #9).
- Live metadata server tests do not block the image (#4).

## Log

- 2026-11-28: forked; A, B, C, D and the guess feature merged into `develop`; fork image deployed as bookshelf-audio on dontpanic.
- 2026-11-28: A offered as pennydreadful/bookshelf#203 (owner said yes).
- 2026-11-29: E (audiobook ASIN) merged into `develop`; offer branch and draft text ready, queued behind #203.
- 2026-11-29: F (no rescan of every root folder on author add when set to Never) merged into `develop` for murphy360/tome#164; not offered yet.
- 2026-11-30: carried upstream #186 by 4o66 (`carry/upstream-186`, rebased to keep the author). The Hardcover rebuild's library scans died on it 9 times, 7 still in its logs ("Sequence contains no matching element" in `ImportApprovedBooks`). murphy360/tome#226.
- 2026-11-30: G (tolerate duplicate HttpResponse cache rows) for murphy360/tome#226. Two requests for the same metadata URL that finished together each stored a row in cache.db, and `FindByUrl`'s `SingleOrDefault` then failed every search touching it (3 URLs on bookshelf-audio). Upstream #73 is the same crash; the maintainer put it down to the metadata server, but the duplicates are Bookshelf's own cache rows. Offer branch `offer/tolerate-duplicate-metadata` (one commit on upstream `develop`, authored by the owner), draft `~/Software/bookshelf-upstream-pr-F-duplicate-metadata.md`, not posted.
- 2026-12-03: I (rescan keeps an imported link) for murphy360/tome#292. A rescan after Tome's tag filler touched Children of Dune moved its file record from book 669 to an Italian Dune Messiah edition (671); the manual import preview picked 671 even with the tags undone. Local only; offering it upstream is the owner's call.
- 2026-12-04: J (rescan updates a linked file in place) for murphy360/tome#292. After Tome's tag filler added series tags to the 17 files of Wizard and Glass (book 122), a rescan ran ImportApprovedBooks and re-imported them into the same book under new record ids (2961.. to 3679..). #16 kept the files, but a re-import is the path that lost the Dark Tower downloads on 2026-12-01 (tome#246). Local only; offering it upstream is the owner's call.
