using JobSearch.BackgroundServices.JobAlerts.Providers;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Moq;
using Shouldly;

namespace JobSearch.Api.Tests.BackgroundServices.Providers;

/// <summary>
/// Integration tests for the CryptoJobsListRssProvider.
/// These tests verify that the Playwright-based provider can successfully
/// bypass Cloudflare protection and fetch RSS job listings from cryptojobslist.com.
/// Note: These tests require Playwright browsers to be installed and network access.
/// </summary>
[Trait("Category", "Integration")]
public class CryptoJobsListRssProviderIntegrationTests
{
    private const string RssUrl = "https://cryptojobslist.com/jobs.rss";

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldReturnJobOffers()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<CryptoJobsListRssProvider>>();
        var provider = new CryptoJobsListRssProvider(mockLogger.Object);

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
        var mockLogger = new Mock<IStructuredLogger<CryptoJobsListRssProvider>>();
        var provider = new CryptoJobsListRssProvider(mockLogger.Object);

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
    public void ProviderType_ShouldBeCryptoJobsListRss()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<CryptoJobsListRssProvider>>();
        var provider = new CryptoJobsListRssProvider(mockLogger.Object);

        // Assert
        provider.ProviderType.ShouldBe(JobAlertProviderType.CryptoJobsListRss);
    }

    [Fact]
    public async Task FetchAsync_WithInvalidUrl_ShouldReturnEmptyAndLogError()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<CryptoJobsListRssProvider>>();
        var provider = new CryptoJobsListRssProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync("https://invalid-url-that-does-not-exist.example.com/feed.rss");

        // Assert
        jobs.ShouldBeEmpty();
        mockLogger.Verify(
            l => l.LogErrorEvent(
                It.IsAny<Exception>(),
                "job_alerts.cryptojobslist",
                "fetch_error",
                It.IsAny<(string, object?)[]>()),
            Times.Once);
    }
}
