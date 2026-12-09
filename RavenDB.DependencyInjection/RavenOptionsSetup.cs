using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Raven.Client.Documents;
using System;

namespace Raven.DependencyInjection
{
    /// <summary>
    /// The configurations for <see cref="RavenOptions"/>.
    /// </summary>
    public class RavenOptionsSetup : IConfigureOptions<RavenOptions>, IPostConfigureOptions<RavenOptions>
    {
        private readonly IHostEnvironment host;
        private readonly IConfiguration config;
        private readonly IRavenCertificateProvider certificateProvider;

        /// <summary>
        /// The constructor for <see cref="RavenOptionsSetup"/>.
        /// </summary>
        /// <param name="hosting"></param>
        /// <param name="configuration"></param>
        public RavenOptionsSetup(
            IHostEnvironment hosting,
            IConfiguration configuration)
            : this(hosting, configuration, new RavenCertificateProvider(hosting))
        {
        }

        /// <summary>
        /// The constructor for <see cref="RavenOptionsSetup"/>.
        /// </summary>
        /// <param name="hosting"></param>
        /// <param name="configuration"></param>
        /// <param name="certificateProvider"></param>
        public RavenOptionsSetup(
            IHostEnvironment hosting,
            IConfiguration configuration,
            IRavenCertificateProvider certificateProvider)
        {
            host = hosting;
            config = configuration;
            this.certificateProvider = certificateProvider ?? throw new ArgumentNullException(nameof(certificateProvider));
        }


        /// <summary>
        /// The default configuration if needed.
        /// </summary>
        /// <param name="options"></param>
        public void Configure(RavenOptions options)
        {
            if (options.Settings == null)
            {
                var settings = new RavenSettings();
                config.Bind(options.SectionName, settings);

                options.Settings = settings;
            }

            if (options.HostEnvironment == null)
            {
                options.HostEnvironment = host;
            }

            if (options.GetConfiguration == null)
            {
                options.GetConfiguration = config;
            }
        }

        /// <summary>
        /// Post configuration for <see cref="RavenOptions"/>.
        /// </summary>
        /// <param name="name"></param>
        /// <param name="options"></param>
        public void PostConfigure(string? name, RavenOptions options)
        {
            if (options.Certificate == null)
            {
                options.Certificate = certificateProvider.GetCertificate(options);
            }

            if (options.GetDocumentStore == null)
            {
                options.GetDocumentStore = configureDbStore => GetDocumentStore(options, configureDbStore);
            }
        }

        private static IDocumentStore GetDocumentStore(RavenOptions options, Action<IDocumentStore>? configureDbStore)
        {
            if (string.IsNullOrWhiteSpace(options.Settings?.DatabaseName))
            {
                throw new InvalidOperationException("You haven't configured a DatabaseName. Ensure your appsettings.json contains a RavenSettings section.");
            }
            if (options.Settings.Urls == null || options.Settings.Urls.Length == 0)
            {
                throw new InvalidOperationException("You haven't configured your Raven database URLs. Ensure your appsettings.json contains a RavenSettings section.");
            }

            var documentStore = new DocumentStore
            {
                Urls = (string[])options.Settings.Urls.Clone(),
                Database = options.Settings.DatabaseName
            };

            if (options.Certificate != null)
            {
                documentStore.Certificate = options.Certificate;
            }

            configureDbStore?.Invoke(documentStore);

            documentStore.Initialize();

            return documentStore;
        }

    }
}
