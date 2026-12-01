using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration.Framework;
using NzbDrone.Core.Http;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Http
{
    [TestFixture]
    public class CachedHttpResponseRepositoryFixture : DbTest<CachedHttpResponseRepository, CachedHttpResponse>
    {
        private const string Url = "http://metadata/author/1";

        protected override MigrationType MigrationType => MigrationType.Cache;

        private CachedHttpResponse GivenResponse(string url, string value, DateTime lastRefresh)
        {
            return Storage.Insert(new CachedHttpResponse
            {
                Url = url,
                Value = value,
                StatusCode = 200,
                LastRefresh = lastRefresh,
                Expiry = lastRefresh.AddMinutes(30)
            });
        }

        [Test]
        public void should_return_null_when_url_not_cached()
        {
            GivenResponse("http://metadata/author/2", "other", DateTime.UtcNow);

            Subject.FindByUrl(Url).Should().BeNull();
        }

        [Test]
        public void should_return_the_single_response()
        {
            GivenResponse(Url, "only", DateTime.UtcNow);

            Subject.FindByUrl(Url).Value.Should().Be("only");
        }

        [Test]
        public void should_return_newest_of_duplicate_responses_and_remove_the_rest()
        {
            var now = DateTime.UtcNow;
            GivenResponse(Url, "newest", now);
            GivenResponse(Url, "older", now.AddMilliseconds(-20));
            GivenResponse("http://metadata/author/2", "other", now);

            Subject.FindByUrl(Url).Value.Should().Be("newest");

            AllStoredModels.Where(x => x.Url == Url).Select(x => x.Value).Should().BeEquivalentTo(new[] { "newest" });
            AllStoredModels.Should().Contain(x => x.Value == "other");
        }

        [Test]
        public void should_prefer_highest_id_when_duplicates_were_refreshed_together()
        {
            var now = DateTime.UtcNow;
            GivenResponse(Url, "first", now);
            GivenResponse(Url, "second", now);

            Subject.FindByUrl(Url).Value.Should().Be("second");
            AllStoredModels.Should().ContainSingle(x => x.Url == Url);
        }
    }
}
