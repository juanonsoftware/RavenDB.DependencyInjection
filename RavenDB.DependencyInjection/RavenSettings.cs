using Microsoft.Extensions.Hosting;
using System;

namespace Raven.DependencyInjection
{
    /// <summary>
    /// Contains settings for RavenDB, such as the URL to the database.
    /// </summary>
    public class RavenSettings
    {
        /// <summary>
        /// The absolute HTTP or HTTPS URLs where the database resides.
        /// </summary>
        public string[] Urls { get; set; } = Array.Empty<string>();

        /// <summary>
        /// The name of the database.
        /// </summary>
        public string DatabaseName { get; set; } = string.Empty;

        /// <summary>
        /// The PFX certificate path to use to connect to Raven. Relative paths are resolved against <see cref="IHostEnvironment.ContentRootPath"/>; absolute paths remain absolute. For example, "Certificates/foo.pfx" or "D:\\Keys\\foo.pfx" may be used. Files outside the content root are allowed. If null or empty, no file certificate will be used.
        /// </summary>
        public string? CertFilePath { get; set; }

        /// <summary>
        /// The PFX certificate encoded as a Base64 string. This takes precedence over <see cref="CertFilePath"/> when both are configured. If null or empty, no Base64 certificate will be used.
        /// </summary>
        public string? CertFileBase64 { get; set; }

        /// <summary>
        /// The password to use for the certificate.
        /// </summary>
        public string? CertPassword { get; set; }
    }
}
