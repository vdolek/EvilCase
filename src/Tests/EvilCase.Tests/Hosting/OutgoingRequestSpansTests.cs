using System.Diagnostics;
using EvilBrains.EvilCase.Host;

namespace EvilBrains.EvilCase.Tests.Hosting;

public class OutgoingRequestSpansTests
{
    [Test]
    public void OnlyThePathOfAPublishedListReachesTheSpan()
    {
        using var list = Request("GET", "http://crl.example.test/crl/issuer.crl");
        using var status = Request("GET", "http://ocsp.example.test/OCSP/MFEwTzBNMEswSTAJBgUrDgMCGgUABBQ?key=s3cr3t");
        using var posted = Request("POST", "http://user:s3cr3t@ocsp.example.test/");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(list.DisplayName, Is.EqualTo("GET crl.example.test/crl/issuer.crl"));
            Assert.That(list.GetTagItem("url.full"), Is.EqualTo("http://crl.example.test/crl/issuer.crl"));
            Assert.That(status.DisplayName, Is.EqualTo("GET ocsp.example.test/…"), "a trace never holds the content of a path");
            Assert.That(status.GetTagItem("url.full"), Is.EqualTo("http://ocsp.example.test/…"), "a trace never holds the content of a path");
            Assert.That(posted.DisplayName, Is.EqualTo("POST ocsp.example.test/"));
            Assert.That(posted.GetTagItem("url.full"), Is.EqualTo("http://ocsp.example.test/"), "a trace never holds user info");
        }
    }

    [Test]
    public void AnOutgoingRequestCarriesNoTraceContext()
    {
        using var host = new EvilCaseHost();
        using var client = host.CreateClient();
        using var activity = new Activity("outgoing").SetIdFormat(ActivityIdFormat.W3C).Start();
        var headers = new List<string>();

        DistributedContextPropagator.Current.Inject(activity, carrier: null, (_, name, _) => headers.Add(name));

        Assert.That(headers, Is.Empty, "a certificate authority never learns the trace of a request");
    }

    private static Activity Request(string method, string url)
    {
        var activity = new Activity("System.Net.Http.HttpRequestOut") { DisplayName = method };

        activity.SetTag("http.request.method", method);
        activity.SetTag("url.full", url);

        using var processor = new OutgoingRequestSpans();
        processor.OnEnd(activity);

        return activity;
    }
}
