using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Raven.DependencyInjection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RavenDB.DependencyInjection.Tests;

public class RavenCertificateProviderTests
{
    [Fact]
    public void InvalidBase64_ThrowsInvalidOperationException()
    {
        using var directory = new TemporaryDirectory();
        var provider = new RavenCertificateProvider(new TestHostEnvironment(directory.Path));
        var options = new RavenOptions
        {
            Settings = new RavenSettings { CertFileBase64 = "not-base64" }
        };

        Assert.Throws<InvalidOperationException>(() => provider.GetCertificate(options));
    }

    [Fact]
    public void Base64Certificate_LoadsWithEphemeralKey()
    {
        using var directory = new TemporaryDirectory();
        var password = "test-password";
        var pfxBytes = CreatePfx(password);
        var provider = new RavenCertificateProvider(new TestHostEnvironment(directory.Path));
        var options = new RavenOptions
        {
            Settings = new RavenSettings
            {
                CertFileBase64 = Convert.ToBase64String(pfxBytes),
                CertPassword = password
            }
        };

        using var certificate = provider.GetCertificate(options);

        Assert.NotNull(certificate);
        Assert.True(certificate.HasPrivateKey);
    }

    [Fact]
    public void RelativeCertificatePath_ResolvesFromContentRoot()
    {
        using var directory = new TemporaryDirectory();
        var password = "test-password";
        var relativePath = Path.Combine("Certificates", "raven.pfx");
        var fullPath = Path.Combine(directory.Path, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllBytes(fullPath, CreatePfx(password));

        var provider = new RavenCertificateProvider(new TestHostEnvironment(directory.Path));
        var options = new RavenOptions
        {
            Settings = new RavenSettings
            {
                CertFilePath = relativePath,
                CertPassword = password
            }
        };

        using var certificate = provider.GetCertificate(options);

        Assert.NotNull(certificate);
        Assert.True(certificate.HasPrivateKey);
    }

    [Fact]
    public void MissingCertificateFile_ThrowsWithResolvedPath()
    {
        using var directory = new TemporaryDirectory();
        var provider = new RavenCertificateProvider(new TestHostEnvironment(directory.Path));
        var options = new RavenOptions
        {
            Settings = new RavenSettings { CertFilePath = "missing.pfx" }
        };

        var exception = Assert.Throws<InvalidOperationException>(() => provider.GetCertificate(options));

        Assert.Contains(directory.Path, exception.Message);
        Assert.Contains("missing.pfx", exception.Message);
    }

    [Fact]
    public void Base64TakesPrecedenceOverFilePath()
    {
        using var directory = new TemporaryDirectory();
        var password = "test-password";
        var provider = new RavenCertificateProvider(new TestHostEnvironment(directory.Path));
        var options = new RavenOptions
        {
            Settings = new RavenSettings
            {
                CertFileBase64 = Convert.ToBase64String(CreatePfx(password)),
                CertFilePath = "missing.pfx",
                CertPassword = password
            }
        };

        using var certificate = provider.GetCertificate(options);

        Assert.NotNull(certificate);
    }

    private static byte[] CreatePfx(string password)
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=RavenTest", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        return certificate.Export(X509ContentType.Pfx, password);
    }

    private sealed class TestHostEnvironment(string contentRootPath) : IHostEnvironment
    {
        public string ApplicationName { get; set; } = "Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ContentRootPath { get; set; } = contentRootPath;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "RavenOptionsTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, true);
            }
        }
    }
}
