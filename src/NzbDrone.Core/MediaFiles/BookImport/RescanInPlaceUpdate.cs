using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.BookImport
{
    public interface IRescanInPlaceUpdate
    {
        void KeepLinkedFilesInPlace(List<ImportDecision<LocalBook>> decisions);
    }

    // A library rescan re-identifies every file whose size or modified time changed, and an approved
    // decision for it runs a full import: the book file record is deleted and added again under a new
    // id, tags are written and "imported" events go out. When the file is already linked to the very
    // book the rescan matched, only its tags, size or modified time changed (another tool filled in a
    // series tag or added cover art). Its decision is rejected instead, so the scan updates the existing
    // record in place (size, modified, media info, quality) and imports nothing. A file the rescan
    // matched to another book is the rescan link guard's job, and downloads never come through here.
    public class RescanInPlaceUpdate : IRescanInPlaceUpdate
    {
        private readonly IMediaFileService _mediaFileService;
        private readonly Logger _logger;

        public RescanInPlaceUpdate(IMediaFileService mediaFileService, Logger logger)
        {
            _mediaFileService = mediaFileService;
            _logger = logger;
        }

        public void KeepLinkedFilesInPlace(List<ImportDecision<LocalBook>> decisions)
        {
            var matched = decisions
                .Where(d => d.Approved && d.Item.ExistingFile && d.Item.Book != null && d.Item.Book.Id > 0)
                .ToList();

            if (!matched.Any())
            {
                return;
            }

            var linkedFiles = _mediaFileService.GetFileWithPath(matched.Select(d => d.Item.Path).ToList())
                .Where(f => f.EditionId > 0 && f.Edition?.Value != null)
                .GroupBy(f => f.Path, PathEqualityComparer.Instance)
                .ToDictionary(g => g.Key, g => g.First(), PathEqualityComparer.Instance);

            var kept = 0;

            foreach (var decision in matched)
            {
                if (!linkedFiles.TryGetValue(decision.Item.Path, out var linkedFile) ||
                    linkedFile.Edition.Value.BookId != decision.Item.Book.Id)
                {
                    continue;
                }

                decision.Reject(new Rejection($"Already linked to book {decision.Item.Book.Id} as file {linkedFile.Id}, updated in place"));
                _logger.Debug("Rescan updates {0} in place: already linked to book {1} as file {2}", decision.Item.Path, decision.Item.Book.Id, linkedFile.Id);
                kept++;
            }

            if (kept > 0)
            {
                _logger.Info("Rescan updated {0} changed file(s) in place that were already linked to the book it matched; nothing imported", kept);
            }
        }
    }
}
