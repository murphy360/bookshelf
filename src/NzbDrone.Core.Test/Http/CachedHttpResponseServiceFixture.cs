using System;
using System.Net;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Http;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Http
{
    [TestFixture]
    public class CachedHttpResponseServiceFixture : CoreTest<CachedHttpResponseService>
    {
        private HttpRequest _request;

        [SetUp]
        public void Setup()
        {
            _request = new HttpRequest("http://metadata/author/1");

            Mocker.GetMock<IHttpClient>()
                .Setup(x => x.Get(It.IsAny<HttpRequest>()))
                .Returns((HttpRequest r) => new HttpResponse(r, new HttpHeader(), "fresh", HttpStatusCode.OK));
        }

        [Test]
        public void should_update_a_response_stored_while_the_request_was_in_flight()
        {
            var storedMeanwhile = new CachedHttpResponse { Id = 7, Url = _request.Url.ToString(), Value = "old" };

            Mocker.GetMock<ICachedHttpResponseRepository>()
                .SetupSequence(x => x.FindByUrl(_request.Url.ToString()))
                .Returns((CachedHttpResponse)null)
                .Returns(storedMeanwhile);

            Subject.Get(_request, true, TimeSpan.FromMinutes(30));

            Mocker.GetMock<ICachedHttpResponseRepository>()
                .Verify(x => x.Upsert(It.Is<CachedHttpResponse>(c => c.Id == 7 && c.Value == "fresh")), Times.Once());
        }

        [Test]
        public void should_insert_a_response_not_stored_yet()
        {
            Subject.Get(_request, true, TimeSpan.FromMinutes(30));

            Mocker.GetMock<ICachedHttpResponseRepository>()
                .Verify(x => x.Upsert(It.Is<CachedHttpResponse>(c => c.Id == 0 && c.Value == "fresh")), Times.Once());
        }

        [Test]
        public void should_return_an_unexpired_cached_response_without_a_request()
        {
            Mocker.GetMock<ICachedHttpResponseRepository>()
                .Setup(x => x.FindByUrl(_request.Url.ToString()))
                .Returns(new CachedHttpResponse { Id = 7, Value = "cached", StatusCode = 200, Expiry = DateTime.UtcNow.AddMinutes(5) });

            Subject.Get(_request, true, TimeSpan.FromMinutes(30));

            Mocker.GetMock<IHttpClient>().Verify(x => x.Get(It.IsAny<HttpRequest>()), Times.Never());
        }
    }
}
