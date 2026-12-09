using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;

namespace Raven.DependencyInjection
{
    /// <summary>
    /// Validates RavenDB options without performing certificate or filesystem I/O.
    /// </summary>
    public sealed class RavenOptionsValidator : IValidateOptions<RavenOptions>
    {
        /// <inheritdoc />
        public ValidateOptionsResult Validate(string? name, RavenOptions options)
        {
            if (options == null)
            {
                return ValidateOptionsResult.Fail("RavenOptions must not be null.");
            }

            var failures = new List<string>();
            var settings = options.Settings;

            if (settings == null)
            {
                failures.Add("RavenSettings must be configured.");
                return ValidateOptionsResult.Fail(failures);
            }

            if (string.IsNullOrWhiteSpace(settings.DatabaseName))
            {
                failures.Add("DatabaseName must not be empty.");
            }

            if (settings.Urls == null || settings.Urls.Length == 0)
            {
                failures.Add("At least one RavenDB URL must be configured.");
            }
            else
            {
                foreach (var url in settings.Urls)
                {
                    if (!Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri) ||
                        (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                    {
                        failures.Add($"Invalid RavenDB URL: '{url}'. URLs must be absolute HTTP or HTTPS addresses.");
                    }
                }
            }

            if (options.Certificate != null && !options.Certificate.HasPrivateKey)
            {
                failures.Add("The supplied Raven certificate must contain a private key.");
            }

            return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures);
        }
    }
}
