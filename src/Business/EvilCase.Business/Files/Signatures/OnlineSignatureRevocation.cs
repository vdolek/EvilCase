using System.Security.Cryptography.X509Certificates;
using EvilBrains.EvilCase.Business.Tracing;
using Microsoft.Extensions.Logging;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.X509.Extension;

namespace EvilBrains.EvilCase.Business.Files.Signatures;

/// <summary>
/// Asks the issuers named in the chain's certificates (OCSP or CRL) for today's status; for a revoked certificate, reads the
/// revocation date from its issuer's CRL.
/// </summary>
internal sealed class OnlineSignatureRevocation(TimeProvider timeProvider, ILogger<OnlineSignatureRevocation> logger) : ISignatureRevocation
{
    private static readonly TimeSpan UrlRetrievalTimeout = TimeSpan.FromSeconds(10);

    private static readonly HttpClient CrlClient = new() { Timeout = UrlRetrievalTimeout, MaxResponseContentBufferSize = 64 * 1024 * 1024 };

    public SignatureRevocation CheckRevocation(X509Certificate2 certificate, SignatureTrust trust)
    {
        using var span = Spans.Source.StartActivity("Check certificate revocation");

        var now = timeProvider.GetUtcNow().UtcDateTime;

        using var chain = trust.NewChain();
        var policy = chain.ChainPolicy;

        // A list fetched today speaks of today, so the chain is built now; the certificate may have expired since its timestamp.
        policy.VerificationTime = now;
        policy.VerificationFlags = X509VerificationFlags.IgnoreNotTimeValid;
        policy.RevocationMode = X509RevocationMode.Online;
        policy.RevocationFlag = X509RevocationFlag.ExcludeRoot;
        policy.UrlRetrievalTimeout = UrlRetrievalTimeout;

        var built = chain.Build(certificate);

        // A status read through a host intermediate is not the bundled hierarchy's.
        if (!trust.IsWithinBundle(chain))
        {
            logger.LogWarning("Revocation status of certificate {Thumbprint} is unknown, the chain left the bundled certificates", certificate.Thumbprint);

            return new SignatureRevocation { Status = SignatureRevocationStatus.Unknown, Checked = now };
        }

        // ChainStatus still lists NotTimeValid under IgnoreNotTimeValid; only Build's answer applies the flag.
        if (built)
            return new SignatureRevocation { Status = SignatureRevocationStatus.NotRevoked, Checked = now };

        var flags = chain.ChainStatus.Aggregate(X509ChainStatusFlags.NoError, static (all, status) => all | status.Status);

        if (flags.HasFlag(X509ChainStatusFlags.Revoked))
        {
            // Another certificate of unknown status may have been revoked earlier, so no date is given.
            var settled = !flags.HasFlag(X509ChainStatusFlags.RevocationStatusUnknown) && !flags.HasFlag(X509ChainStatusFlags.OfflineRevocation);

            return new SignatureRevocation { Status = SignatureRevocationStatus.Revoked, Checked = now, Revoked = settled ? this.RevocationDate(chain) : null };
        }

        logger.LogWarning("Revocation status of certificate {Thumbprint} is unknown, chain status {ChainStatus}", certificate.Thumbprint, flags);

        return new SignatureRevocation { Status = SignatureRevocationStatus.Unknown, Checked = now };
    }

    /// <summary>
    /// The earliest date a revoked certificate of <paramref name="chain"/> was revoked, or null where any such date is not known.
    /// </summary>
    private DateTime? RevocationDate(X509Chain chain)
    {
        var elements = chain.ChainElements;
        DateTime? earliest = null;

        for (var i = 0; i < elements.Count - 1; i++)
        {
            if (!elements[i].ChainElementStatus.Any(static status => status.Status.HasFlag(X509ChainStatusFlags.Revoked)))
                continue;

            if (this.RevocationDate(elements[i].Certificate, elements[i + 1].Certificate) is not { } revoked)
                return null;

            earliest = earliest is { } known && known < revoked ? known : revoked;
        }

        return earliest;
    }

    /// <summary>
    /// The date the CRL at a distribution point of <paramref name="certificate"/>, signed by <paramref name="issuer"/>, states it
    /// was revoked, or null.
    /// </summary>
    private DateTime? RevocationDate(X509Certificate2 certificate, X509Certificate2 issuer)
    {
        var target = new Org.BouncyCastle.X509.X509Certificate(certificate.RawData);
        var signer = new Org.BouncyCastle.X509.X509Certificate(issuer.RawData);

        foreach (var url in DistributionPoints(target))
        {
            try
            {
                using var response = CrlClient.Send(new HttpRequestMessage(HttpMethod.Get, url)).EnsureSuccessStatusCode();
                using var content = new MemoryStream();
                response.Content.ReadAsStream().CopyTo(content);

                var crl = new Org.BouncyCastle.X509.X509CrlParser().ReadCrl(content.ToArray());
                if (crl?.IssuerDN.Equivalent(signer.SubjectDN) != true)
                    continue;

                crl.Verify(signer.GetPublicKey());

                if (crl.GetRevokedCertificate(target.SerialNumber) is { } entry)
                    return RevocationDate(entry);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // A failed download, a CRL BouncyCastle cannot read or one its issuer did not sign.
                logger.LogWarning(exception, "Revocation date of certificate {Thumbprint} not read from {Url}", certificate.Thumbprint, url);
            }
        }

        return null;
    }

    /// <summary>
    /// The earlier of the entry's revocation date and invalidity date; null for a compromised key without an invalidity date,
    /// whose compromise may predate any signature.
    /// </summary>
    private static DateTime? RevocationDate(Org.BouncyCastle.X509.X509CrlEntry entry)
    {
        var revoked = entry.RevocationDate.ToUniversalTime();

        if (X509ExtensionUtilities.FromExtensionValue(entry, X509Extensions.InvalidityDate) is { } invalidity)
        {
            var invalid = Asn1GeneralizedTime.GetInstance(invalidity).ToDateTime().ToUniversalTime();

            return invalid < revoked ? invalid : revoked;
        }

        if (X509ExtensionUtilities.FromExtensionValue(entry, X509Extensions.ReasonCode) is { } reason
            && DerEnumerated.GetInstance(reason).IntValueExact is CrlReason.KeyCompromise or CrlReason.CACompromise)
        {
            return null;
        }

        return revoked;
    }

    private static List<Uri> DistributionPoints(Org.BouncyCastle.X509.X509Certificate certificate)
    {
        if (X509ExtensionUtilities.FromExtensionValue(certificate, X509Extensions.CrlDistributionPoints) is not { } extension)
            return [];

        return
        [
            .. CrlDistPoint.GetInstance(extension)
                .GetDistributionPoints()
                .Where(static point => point.DistributionPointName is { Type: DistributionPointName.FullName })
                .SelectMany(static point => GeneralNames.GetInstance(point.DistributionPointName.Name).GetNames())
                .Where(static name => name.TagNo == GeneralName.UniformResourceIdentifier)
                .Select(static name => Uri.TryCreate(DerIA5String.GetInstance(name.Name).GetString(), UriKind.Absolute, out var uri) ? uri : null)
                .OfType<Uri>()
                .Where(static uri => uri.Scheme is "http" or "https"),
        ];
    }
}
