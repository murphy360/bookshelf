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
- This change is one fork-only commit. It is never offered upstream.

### Features

Listed here as they land, newest last, each with its upstream status.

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
