using Microsoft.Extensions.Hosting;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Raven.DependencyInjection
{
    /// <summary>
    /// Loads RavenDB certificates from Base64 or filesystem configuration.
    /// </summary>
    public sealed class RavenCertificateProvider : IRavenCertificateProvider
    {
        private readonly IHostEnvironment host;

        /// <summary>
        /// Creates a certificate provider.
        /// </summary>
        public RavenCertificateProvider(IHostEnvironment host)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
        }

        /// <inheritdoc />
        public X509Certificate2? GetCertificate(RavenOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (options.Certificate != null)
            {
                return options.Certificate;
            }

            var settings = options.Settings;
            var base64 = settings?.CertFileBase64;

            if (!string.IsNullOrWhiteSpace(base64))
            {
                try
                {
                    var bytes = Convert.FromBase64String(base64);
                    return LoadCertificate(() => new X509Certificate2(
                        bytes,
                        settings?.CertPassword,
                        X509KeyStorageFlags.EphemeralKeySet));
                }
                catch (FormatException exception)
                {
                    throw new InvalidOperationException("The Raven certificate in CertFileBase64 is not valid Base64.", exception);
                }
            }

            var configuredPath = settings?.CertFilePath;
            if (string.IsNullOrWhiteSpace(configuredPath))
            {
                return null;
            }

            string fullPath;
            try
            {
                fullPath = Path.IsPathRooted(configuredPath)
                    ? Path.GetFullPath(configuredPath)
                    : Path.GetFullPath(Path.Combine(host.ContentRootPath, configuredPath));
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
            {
                throw new InvalidOperationException("The Raven certificate file path is invalid.", exception);
            }

            if (!File.Exists(fullPath))
            {
                throw new InvalidOperationException($"The Raven certificate file, {configuredPath}, is missing. Expected it at {fullPath}.");
            }

            try
            {
                return LoadCertificate(() => new X509Certificate2(
                    fullPath,
                    settings?.CertPassword,
                    X509KeyStorageFlags.EphemeralKeySet));
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or CryptographicException)
            {
                throw new InvalidOperationException(
                    "The Raven certificate file is invalid or could not be opened with CertPassword.",
                    exception);
            }
        }

        private static X509Certificate2 LoadCertificate(Func<X509Certificate2> loader)
        {
            X509Certificate2 certificate;

            try
            {
                certificate = loader();
            }
            catch (CryptographicException exception)
            {
                throw new InvalidOperationException(
                    "The Raven certificate is invalid or could not be opened with CertPassword.",
                    exception);
            }

            if (!certificate.HasPrivateKey)
            {
                certificate.Dispose();
                throw new InvalidOperationException("The Raven certificate must contain a private key.");
            }

            return certificate;
        }
    }
}
