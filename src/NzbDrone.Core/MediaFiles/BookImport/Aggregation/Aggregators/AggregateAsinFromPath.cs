using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.BookImport.Aggregation.Aggregators
{
    // Audiobook tools such as Libation name each book "Title [ASIN]". When a file's
    // tags carry no ASIN, take it from the file name or its folder so identification
    // can search by ASIN instead of by title.
    public class AggregateAsinFromPath : IAggregate<LocalEdition>
    {
        private readonly Logger _logger;

        public AggregateAsinFromPath(Logger logger)
        {
            _logger = logger;
        }

        public LocalEdition Aggregate(LocalEdition release, bool others)
        {
            foreach (var track in release.LocalBooks)
            {
                if (track.FileTrackInfo == null || track.FileTrackInfo.Asin.IsNotNullOrWhiteSpace())
                {
                    continue;
                }

                var asin = AsinParser.ParseFromPath(track.Path);

                if (asin != null)
                {
                    _logger.Debug("Got ASIN {0} from path {1}", asin, track.Path);
                    track.FileTrackInfo.Asin = asin;
                }
            }

            return release;
        }
    }
}
