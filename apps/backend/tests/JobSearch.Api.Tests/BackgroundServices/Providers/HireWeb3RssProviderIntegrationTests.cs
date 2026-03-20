using JobSearch.BackgroundServices.JobAlerts.Providers;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Moq;
using Shouldly;

namespace JobSearch.Api.Tests.BackgroundServices.Providers;

/// <summary>
/// Integration tests for the HireWeb3RssProvider.
/// These tests verify that the provider can successfully fetch RSS job listings
/// from HireWeb3 (crypto/web3 specific jobs).
/// Note: These tests require network access.
/// </summary>
[Trait("Category", "Integration")]
public class HireWeb3RssProviderIntegrationTests
{
    private const string RssUrl = "https://hireweb3.io/job/rss";

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldReturnJobOffers()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<HireWeb3RssProvider>>();
        var httpClient = new HttpClient();
        var provider = new HireWeb3RssProvider(httpClient, mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(RssUrl);

        // Assert
        var jobList = jobs.ToList();
        jobList.ShouldNotBeEmpty();

        // Verify job structure
        var firstJob = jobList.First();
        firstJob.Title.ShouldNotBeNullOrWhiteSpace();
        firstJob.Url.ShouldNotBeNullOrWhiteSpace();
        firstJob.RawContent.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldParseJobMetadata()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<HireWeb3RssProvider>>();
        var httpClient = new HttpClient();
        var provider = new HireWeb3RssProvider(httpClient, mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(RssUrl);

        // Assert
        var jobList = jobs.ToList();
        jobList.ShouldNotBeEmpty();

        // Content should contain structured information
        var firstJob = jobList.First();
        firstJob.RawContent.ShouldNotBeNullOrWhiteSpace();
        firstJob.RawContent!.ShouldContain("Title:");

        // Jobs should have valid URLs from hireweb3.io
        jobList.All(j => !string.IsNullOrWhiteSpace(j.Url)).ShouldBeTrue();
        jobList.All(j => j.Url.StartsWith("http")).ShouldBeTrue();
    }

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldExtractCustomElements()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<HireWeb3RssProvider>>();
        var httpClient = new HttpClient();
        var provider = new HireWeb3RssProvider(httpClient, mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(RssUrl);

        // Assert
        var jobList = jobs.ToList();
        jobList.ShouldNotBeEmpty();

        // At least some jobs should have company info from custom elements
        var jobsWithCompany = jobList.Where(j => !string.IsNullOrWhiteSpace(j.Company)).ToList();
        jobsWithCompany.ShouldNotBeEmpty();

        // Category should be Web3/Crypto for all jobs
        jobList.All(j => j.Category == "Web3/Crypto").ShouldBeTrue();
    }

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldExtractLocationInfo()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<HireWeb3RssProvider>>();
        var httpClient = new HttpClient();
        var provider = new HireWeb3RssProvider(httpClient, mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(RssUrl);

        // Assert
        var jobList = jobs.ToList();
        jobList.ShouldNotBeEmpty();

        // At least some jobs should have location info
        var jobsWithLocation = jobList.Where(j => !string.IsNullOrWhiteSpace(j.Location)).ToList();
        jobsWithLocation.ShouldNotBeEmpty();
    }

    [Fact]
    public void ProviderType_ShouldBeHireWeb3Rss()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<HireWeb3RssProvider>>();
        var httpClient = new HttpClient();
        var provider = new HireWeb3RssProvider(httpClient, mockLogger.Object);

        // Assert
        provider.ProviderType.ShouldBe(JobAlertProviderType.HireWeb3Rss);
    }

    [Fact]
    public async Task FetchAsync_WithInvalidUrl_ShouldReturnEmptyAndLogError()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<HireWeb3RssProvider>>();
        var httpClient = new HttpClient();
        var provider = new HireWeb3RssProvider(httpClient, mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync("https://invalid-url-that-does-not-exist.example.com/feed.rss");

        // Assert
        jobs.ShouldBeEmpty();
        mockLogger.Verify(
            l => l.LogErrorEvent(
                It.IsAny<Exception>(),
                "job_alerts.hireweb3",
                "fetch_error",
                It.IsAny<(string, object?)[]>()),
            Times.Once);
    }
}
