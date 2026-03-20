using JobSearch.BackgroundServices.JobAlerts.Providers;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Moq;
using Shouldly;

namespace JobSearch.Api.Tests.BackgroundServices.Providers;

/// <summary>
/// Integration tests for the RemoteOKApiProvider.
/// These tests verify that the Playwright-based provider can successfully
/// bypass Cloudflare protection and fetch JSON job listings from remoteok.com.
/// Note: These tests require Playwright browsers to be installed and network access.
/// </summary>
[Trait("Category", "Integration")]
public class RemoteOKApiProviderIntegrationTests
{
    private const string ApiUrl = "https://remoteok.com/api";

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldReturnJobOffers()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<RemoteOKApiProvider>>();
        var provider = new RemoteOKApiProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(ApiUrl);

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
        var mockLogger = new Mock<IStructuredLogger<RemoteOKApiProvider>>();
        var provider = new RemoteOKApiProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(ApiUrl);

        // Assert
        var jobList = jobs.ToList();
        jobList.ShouldNotBeEmpty();

        // Content should contain structured information
        var firstJob = jobList.First();
        firstJob.RawContent.ShouldNotBeNullOrWhiteSpace();
        firstJob.RawContent!.ShouldContain("Title:");

        // Jobs should have valid URLs pointing to remoteok.com
        jobList.All(j => !string.IsNullOrWhiteSpace(j.Url)).ShouldBeTrue();
        jobList.All(j => j.Url.Contains("remoteok.com")).ShouldBeTrue();
    }

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldExtractCompanyAndTags()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<RemoteOKApiProvider>>();
        var provider = new RemoteOKApiProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(ApiUrl);

        // Assert
        var jobList = jobs.ToList();
        jobList.ShouldNotBeEmpty();

        // At least some jobs should have company info
        var jobsWithCompany = jobList.Where(j => !string.IsNullOrWhiteSpace(j.Company)).ToList();
        jobsWithCompany.ShouldNotBeEmpty();

        // At least some jobs should have tags
        var jobsWithTags = jobList.Where(j => !string.IsNullOrWhiteSpace(j.Tags)).ToList();
        jobsWithTags.ShouldNotBeEmpty();
    }

    [Fact]
    public void ProviderType_ShouldBeRemoteOKApi()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<RemoteOKApiProvider>>();
        var provider = new RemoteOKApiProvider(mockLogger.Object);

        // Assert
        provider.ProviderType.ShouldBe(JobAlertProviderType.RemoteOKApi);
    }

    [Fact]
    public async Task FetchAsync_WithInvalidUrl_ShouldReturnEmptyAndLogError()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<RemoteOKApiProvider>>();
        var provider = new RemoteOKApiProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync("https://invalid-url-that-does-not-exist.example.com/api");

        // Assert
        jobs.ShouldBeEmpty();
        mockLogger.Verify(
            l => l.LogErrorEvent(
                It.IsAny<Exception>(),
                "job_alerts.remoteok",
                "fetch_error",
                It.IsAny<(string, object?)[]>()),
            Times.Once);
    }
}
