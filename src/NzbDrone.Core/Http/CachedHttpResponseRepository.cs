using System.Linq;
using NLog;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Http
{
    public interface ICachedHttpResponseRepository : IBasicRepository<CachedHttpResponse>
    {
        CachedHttpResponse FindByUrl(string url);
    }

    public class CachedHttpResponseRepository : BasicRepository<CachedHttpResponse>, ICachedHttpResponseRepository
    {
        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(CachedHttpResponseRepository));

        public CachedHttpResponseRepository(ICacheDatabase database,
                                            IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public CachedHttpResponse FindByUrl(string url)
        {
            var responses = Query(x => x.Url == url);

            if (responses.Count <= 1)
            {
                return responses.SingleOrDefault();
            }

            // Two requests for the same url that finish together can each store a row.
            // Keep the newest, so one stray row does not fail every lookup of this url.
            var newest = responses.OrderByDescending(x => x.LastRefresh).ThenByDescending(x => x.Id).First();
            var duplicates = responses.Where(x => x.Id != newest.Id).ToList();

            Logger.Warn("Found {0} cached responses for {1}, keeping the newest and removing {2}", responses.Count, url, duplicates.Count);
            DeleteMany(duplicates);

            return newest;
        }
    }
}
