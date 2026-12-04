using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Books;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.History;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.BookImport
{
    public interface IRescanLinkGuard
    {
        void KeepImportedLinks(List<ImportDecision<LocalBook>> decisions);
        List<string> GetConflicts();
    }

    // A library rescan re-identifies every changed file from its tags and may pick another book, even
    // another edition of a different book whose title is close. A file that an import linked to its book
    // (a download grabbed for that book, or a manual import) keeps that link: the rescan decision for it
    // is rejected, so nothing is moved. When the file's own tags clearly name the other book, the link is
    // still kept, but a warning is logged and shown in System, Status until the next restart. Links with
    // no import behind them change as before, with a log line.
    public class RescanLinkGuard : IRescanLinkGuard
    {
        public const int MaxConflicts = 100;

        private const double TitleMatch = 0.8;
        private const double TitleNoMatch = 0.5;
        private const double AuthorMatch = 0.8;

        private static readonly Regex NonWord = new Regex(@"[^\p{L}\p{N}]+", RegexOptions.Compiled);

        private readonly IMediaFileService _mediaFileService;
        private readonly IHistoryService _historyService;
        private readonly IBookService _bookService;
        private readonly IEditionService _editionService;
        private readonly Logger _logger;

        private readonly object _lock = new ();
        private readonly Dictionary<string, (int BookId, string Message)> _conflicts = new (PathEqualityComparer.Instance);

        public RescanLinkGuard(IMediaFileService mediaFileService,
                               IHistoryService historyService,
                               IBookService bookService,
                               IEditionService editionService,
                               Logger logger)
        {
            _mediaFileService = mediaFileService;
            _historyService = historyService;
            _bookService = bookService;
            _editionService = editionService;
            _logger = logger;
        }

        public void KeepImportedLinks(List<ImportDecision<LocalBook>> decisions)
        {
            var matched = decisions.Where(d => d.Approved && d.Item.Book != null).ToList();

            if (!matched.Any())
            {
                return;
            }

            var linkedFiles = _mediaFileService.GetFileWithPath(matched.Select(d => d.Item.Path).ToList())
                .Where(f => f.EditionId > 0 && f.Edition?.Value != null)
                .GroupBy(f => f.Path, PathEqualityComparer.Instance)
                .ToDictionary(g => g.Key, g => g.First(), PathEqualityComparer.Instance);

            foreach (var decision in matched)
            {
                if (!linkedFiles.TryGetValue(decision.Item.Path, out var linkedFile))
                {
                    continue;
                }

                var linkedBookId = linkedFile.Edition.Value.BookId;
                var newBook = decision.Item.Book;

                if (newBook.Id == linkedBookId)
                {
                    ForgetConflict(decision.Item.Path);
                    continue;
                }

                var linkedBook = GetBook(linkedBookId);
                var linkedName = linkedBook != null ? $"{linkedBookId} ({linkedBook.Title})" : linkedBookId.ToString();
                var newName = $"{newBook.Id} ({newBook.Title})";

                if (!WasLinkedByImport(linkedFile, linkedBookId))
                {
                    _logger.Info("Rescan moves {0} from book {1} to book {2}: the link was not made by an import", decision.Item.Path, linkedName, newName);
                    continue;
                }

                decision.Reject(new Rejection($"Linked to book {linkedName} by an import, kept"));

                var evidence = TagsNameOtherBook(decision.Item, linkedBook, linkedBookId, newBook);

                if (evidence == null)
                {
                    _logger.Info("Rescan kept {0} on book {1}, linked by an import; the rescan matched book {2}", decision.Item.Path, linkedName, newName);
                    continue;
                }

                var message = $"{decision.Item.Path}: kept on book {linkedName}, tags name book {newName} ({evidence})";

                _logger.Warn("Rescan kept {0} on book {1}, linked by an import, although its tags name book {2} ({3}). If the tags are right, move it with Manual Import", decision.Item.Path, linkedName, newName, evidence);

                RecordConflict(decision.Item.Path, linkedBookId, message);
            }
        }

        // Conflicts whose file still sits on the book the rescan kept it on. One moved by Manual Import,
        // or gone, is dropped.
        public List<string> GetConflicts()
        {
            List<KeyValuePair<string, (int BookId, string Message)>> conflicts;

            lock (_lock)
            {
                conflicts = _conflicts.ToList();
            }

            var current = new List<string>();

            foreach (var conflict in conflicts)
            {
                var file = _mediaFileService.GetFileWithPath(conflict.Key);

                if (file?.Edition?.Value?.BookId == conflict.Value.BookId)
                {
                    current.Add(conflict.Value.Message);
                }
                else
                {
                    ForgetConflict(conflict.Key);
                }
            }

            return current;
        }

        private Book GetBook(int bookId)
        {
            try
            {
                return _bookService.GetBook(bookId);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Linked book {0} not found", bookId);
                return null;
            }
        }

        // Trusted: an import of this path into this book, either of a download with a download id
        // (a grabbed release) or a manual import. The file id changes whenever a rescan re-adds the
        // file, so the path is matched as well.
        private bool WasLinkedByImport(BookFile linkedFile, int linkedBookId)
        {
            var imports = _historyService.GetByBook(linkedBookId, EntityHistoryEventType.BookFileImported) ?? new List<EntityHistory>();

            return imports.Any(h =>
                (h.DownloadId.IsNotNullOrWhiteSpace() || (bool.TryParse(GetData(h, HistoryService.MANUAL_IMPORT), out var manual) && manual)) &&
                (GetData(h, "FileId") == linkedFile.Id.ToString() ||
                 PathEqualityComparer.Instance.Equals(GetData(h, "ImportedPath") ?? string.Empty, linkedFile.Path)));
        }

        // History data keys are stored camel-cased, so look them up ignoring case
        private static string GetData(EntityHistory history, string key)
        {
            return history.Data?.FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
        }

        // The tags clearly name the other book: an ISBN or ASIN of one of its editions and of none of the
        // linked book's, or a title and author that match it while the title does not match the linked book.
        private string TagsNameOtherBook(LocalBook item, Book linkedBook, int linkedBookId, Book newBook)
        {
            var tags = item.FileTrackInfo;

            if (tags == null)
            {
                return null;
            }

            var linkedEditions = _editionService.GetEditionsByBook(linkedBookId) ?? new List<Edition>();
            var newEditions = newBook.Id > 0 ? _editionService.GetEditionsByBook(newBook.Id) ?? new List<Edition>() : new List<Edition>();

            if (item.Edition != null && !newEditions.Contains(item.Edition))
            {
                newEditions.Add(item.Edition);
            }

            if (tags.Isbn.IsNotNullOrWhiteSpace() &&
                newEditions.Any(e => SameId(e.Isbn13, tags.Isbn)) &&
                !linkedEditions.Any(e => SameId(e.Isbn13, tags.Isbn)))
            {
                return $"ISBN {tags.Isbn}";
            }

            if (tags.Asin.IsNotNullOrWhiteSpace() &&
                newEditions.Any(e => SameId(e.Asin, tags.Asin)) &&
                !linkedEditions.Any(e => SameId(e.Asin, tags.Asin)))
            {
                return $"ASIN {tags.Asin}";
            }

            var title = Clean(tags.BookTitle.IsNotNullOrWhiteSpace() ? tags.BookTitle : tags.Title);
            var authorName = Clean(item.Author?.Metadata?.Value?.Name);

            if (title.IsNullOrWhiteSpace() || authorName.IsNullOrWhiteSpace() || tags.Authors == null)
            {
                return null;
            }

            var newTitles = newEditions.Select(e => e.Title).Append(newBook.Title);
            var linkedTitles = linkedEditions.Select(e => e.Title).Append(linkedBook?.Title);

            var authorMatches = tags.Authors.Any(a => Clean(a).FuzzyMatch(authorName) >= AuthorMatch);

            if (authorMatches &&
                BestMatch(title, newTitles) >= TitleMatch &&
                BestMatch(title, linkedTitles) < TitleNoMatch)
            {
                return $"title \"{tags.BookTitle ?? tags.Title}\"";
            }

            return null;
        }

        private static double BestMatch(string title, IEnumerable<string> titles)
        {
            return titles.Select(Clean)
                .Where(t => t.IsNotNullOrWhiteSpace())
                .Select(t => Similarity(title, t))
                .DefaultIfEmpty(0)
                .Max();
        }

        // A title with a subtitle or series suffix contains the short title whole
        private static double Similarity(string a, string b)
        {
            var shorter = a.Length <= b.Length ? a : b;
            var longer = a.Length <= b.Length ? b : a;

            if (shorter.Contains(' ') && $" {longer} ".Contains($" {shorter} "))
            {
                return 1.0;
            }

            return a.FuzzyMatch(b);
        }

        private static string Clean(string value)
        {
            return value.IsNullOrWhiteSpace() ? null : NonWord.Replace(value.ToLowerInvariant(), " ").Trim();
        }

        private static bool SameId(string a, string b)
        {
            return a.IsNotNullOrWhiteSpace() && b.IsNotNullOrWhiteSpace() &&
                   string.Equals(a.Replace("-", "").Trim(), b.Replace("-", "").Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private void RecordConflict(string path, int bookId, string message)
        {
            lock (_lock)
            {
                if (_conflicts.Count < MaxConflicts || _conflicts.ContainsKey(path))
                {
                    _conflicts[path] = (bookId, message);
                }
            }
        }

        private void ForgetConflict(string path)
        {
            lock (_lock)
            {
                _conflicts.Remove(path);
            }
        }
    }
}
