using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Raven.DependencyInjection;

namespace RavenDB.DependencyInjection.Tests;

public class RavenOptionsSetupTests
{
    [Fact]
    public void PostConfigure_CapturesOptionsPerInstance()
    {
        var host = new TestHostEnvironment(Path.GetTempPath());
        var configuration = new ConfigurationBuilder().Build();
        var setup = new RavenOptionsSetup(host, configuration, new NullCertificateProvider());

        var first = new RavenOptions
        {
            Settings = new RavenSettings { DatabaseName = string.Empty, Urls = ["http://localhost:8080"] }
        };
        var second = new RavenOptions
        {
            Settings = new RavenSettings { DatabaseName = "SecondDb", Urls = [] }
        };

        setup.PostConfigure("first", first);
        setup.PostConfigure("second", second);

        var firstException = Assert.Throws<InvalidOperationException>(() => first.GetDocumentStore!(null));
        Assert.Contains("DatabaseName", firstException.Message);

        var secondException = Assert.Throws<InvalidOperationException>(() => second.GetDocumentStore!(null));
        Assert.Contains("URLs", secondException.Message);
    }

    [Fact]
    public void Configure_BindsNamedSectionAndUsesHostEnvironment()
    {
        var host = new TestHostEnvironment("/test/content-root");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["NamedRaven:RavenSettings:DatabaseName"] = "NamedDb",
                ["NamedRaven:RavenSettings:Urls:0"] = "https://localhost:8080"
            })
            .Build();
        var setup = new RavenOptionsSetup(host, configuration, new NullCertificateProvider());
        var options = new RavenOptions { SectionName = "NamedRaven:RavenSettings" };

        setup.Configure(options);

        Assert.Same(host, options.HostEnvironment);
        Assert.Same(configuration, options.GetConfiguration);
        Assert.Equal("NamedDb", options.Settings!.DatabaseName);
        Assert.Equal(["https://localhost:8080"], options.Settings.Urls);
    }

    [Fact]
    public void PostConfigure_DoesNotReplaceCustomDocumentStoreFactory()
    {
        var host = new TestHostEnvironment(Path.GetTempPath());
        var setup = new RavenOptionsSetup(host, new ConfigurationBuilder().Build(), new NullCertificateProvider());
        var customFactory = new Func<Action<Raven.Client.Documents.IDocumentStore>?, Raven.Client.Documents.IDocumentStore>(_ => throw new NotSupportedException());
        var options = new RavenOptions { GetDocumentStore = customFactory };

        setup.PostConfigure(Options.DefaultName, options);

        Assert.Same(customFactory, options.GetDocumentStore);
    }

    private sealed class NullCertificateProvider : IRavenCertificateProvider
    {
        public System.Security.Cryptography.X509Certificates.X509Certificate2? GetCertificate(RavenOptions options) => null;
    }

    private sealed class TestHostEnvironment(string contentRootPath) : IHostEnvironment
    {
        public string ApplicationName { get; set; } = "Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ContentRootPath { get; set; } = contentRootPath;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
