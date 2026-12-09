using Microsoft.Extensions.Options;
using Raven.DependencyInjection;

namespace RavenDB.DependencyInjection.Tests;

public class RavenOptionsValidatorTests
{
    private readonly RavenOptionsValidator validator = new();

    [Fact]
    public void ValidOptions_ReturnSuccess()
    {
        var options = new RavenOptions
        {
            Settings = new RavenSettings
            {
                DatabaseName = "TestDb",
                Urls = ["http://localhost:8080"]
            }
        };

        var result = validator.Validate(Options.DefaultName, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingDatabaseName_Fails(string? databaseName)
    {
        var options = new RavenOptions
        {
            Settings = new RavenSettings
            {
                DatabaseName = databaseName!,
                Urls = ["https://localhost:8080"]
            }
        };

        var result = validator.Validate(Options.DefaultName, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, failure => failure.Contains("DatabaseName"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("localhost:8080")]
    [InlineData("ftp://localhost:8080")]
    public void InvalidUrl_Fails(string? url)
    {
        var options = new RavenOptions
        {
            Settings = new RavenSettings
            {
                DatabaseName = "TestDb",
                Urls = url == null ? null! : [url]
            }
        };

        var result = validator.Validate(Options.DefaultName, options);

        Assert.True(result.Failed);
    }
}
