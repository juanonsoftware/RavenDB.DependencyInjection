using System.Security.Cryptography.X509Certificates;

namespace Raven.DependencyInjection
{
    /// <summary>
    /// Resolves a RavenDB certificate from an options instance.
    /// </summary>
    public interface IRavenCertificateProvider
    {
        /// <summary>
        /// Gets the configured certificate, or <see langword="null"/> when no certificate is configured.
        /// </summary>
        X509Certificate2? GetCertificate(RavenOptions options);
    }
}
