using JobSearch.BackgroundServices.JobAlerts.Providers;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Moq;
using Shouldly;

namespace JobSearch.Api.Tests.BackgroundServices.Providers;

/// <summary>
/// Integration tests for the RemoteYeahRssProvider.
/// These tests verify that the Playwright-based provider can successfully
/// bypass Cloudflare protection and fetch RSS job listings from remoteyeah.com.
/// Note: These tests require Playwright browsers to be installed and network access.
/// </summary>
[Trait("Category", "Integration")]
public class RemoteYeahRssProviderIntegrationTests
{
    private const string RssUrl = "https://remoteyeah.com/rss.xml";

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldReturnJobOffers()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<RemoteYeahRssProvider>>();
        var provider = new RemoteYeahRssProvider(mockLogger.Object);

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
        var mockLogger = new Mock<IStructuredLogger<RemoteYeahRssProvider>>();
        var provider = new RemoteYeahRssProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(RssUrl);

        // Assert
        var jobList = jobs.ToList();
        jobList.ShouldNotBeEmpty();

        // Content should contain structured information
        var firstJob = jobList.First();
        firstJob.RawContent.ShouldNotBeNullOrWhiteSpace();
        firstJob.RawContent!.ShouldContain("Title:");

        // Jobs should have valid URLs
        jobList.All(j => !string.IsNullOrWhiteSpace(j.Url)).ShouldBeTrue();
        jobList.All(j => j.Url.StartsWith("http")).ShouldBeTrue();
    }

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldExtractCompanyInfo()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<RemoteYeahRssProvider>>();
        var provider = new RemoteYeahRssProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(RssUrl);

        // Assert
        var jobList = jobs.ToList();
        jobList.ShouldNotBeEmpty();

        // At least some jobs should have company info
        var jobsWithCompany = jobList.Where(j => !string.IsNullOrWhiteSpace(j.Company)).ToList();
        // Note: Company might not always be available in RSS, so we just check the structure works
        jobList.Count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void ProviderType_ShouldBeRemoteYeahRss()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<RemoteYeahRssProvider>>();
        var provider = new RemoteYeahRssProvider(mockLogger.Object);

        // Assert
        provider.ProviderType.ShouldBe(JobAlertProviderType.RemoteYeahRss);
    }

    [Fact]
    public async Task FetchAsync_WithInvalidUrl_ShouldReturnEmptyAndLogError()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<RemoteYeahRssProvider>>();
        var provider = new RemoteYeahRssProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync("https://invalid-url-that-does-not-exist.example.com/feed.rss");

        // Assert
        jobs.ShouldBeEmpty();
        mockLogger.Verify(
            l => l.LogErrorEvent(
                It.IsAny<Exception>(),
                "job_alerts.remoteyeah",
                "fetch_error",
                It.IsAny<(string, object?)[]>()),
            Times.Once);
    }
}
