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
- This change is one fork-only commit. It is never offered upstream.

### Features

Listed here as they land, newest last, each with its upstream status.

- (none yet)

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
