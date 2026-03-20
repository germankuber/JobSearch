using JobSearch.BackgroundServices.JobAlerts.Providers;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Moq;
using Shouldly;

namespace JobSearch.Api.Tests.BackgroundServices.Providers;

/// <summary>
/// Integration tests for the RemotiveApiProvider.
/// These tests verify that the provider can successfully fetch JSON job listings
/// from the Remotive API.
/// Note: These tests require network access.
/// </summary>
[Trait("Category", "Integration")]
public class RemotiveApiProviderIntegrationTests
{
    private const string ApiUrl = "https://remotive.com/api/remote-jobs?category=software-dev";

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldReturnJobOffers()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<RemotiveApiProvider>>();
        var provider = new RemotiveApiProvider(mockLogger.Object);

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
        var mockLogger = new Mock<IStructuredLogger<RemotiveApiProvider>>();
        var provider = new RemotiveApiProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(ApiUrl);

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
    public async Task FetchAsync_FromRealUrl_ShouldExtractCompanyAndLocation()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<RemotiveApiProvider>>();
        var provider = new RemotiveApiProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(ApiUrl);

        // Assert
        var jobList = jobs.ToList();
        jobList.ShouldNotBeEmpty();

        // At least some jobs should have company info
        var jobsWithCompany = jobList.Where(j => !string.IsNullOrWhiteSpace(j.Company)).ToList();
        jobsWithCompany.ShouldNotBeEmpty();

        // Verify the content includes company info
        var jobWithCompany = jobsWithCompany.First();
        jobWithCompany.RawContent.ShouldNotBeNull();
        jobWithCompany.RawContent!.ShouldContain("Company:");
    }

    [Fact]
    public void ProviderType_ShouldBeRemotiveApi()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<RemotiveApiProvider>>();
        var provider = new RemotiveApiProvider(mockLogger.Object);

        // Assert
        provider.ProviderType.ShouldBe(JobAlertProviderType.RemotiveApi);
    }

    [Fact]
    public async Task FetchAsync_WithInvalidUrl_ShouldReturnEmptyAndLogError()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<RemotiveApiProvider>>();
        var provider = new RemotiveApiProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync("https://invalid-url-that-does-not-exist.example.com/api/jobs");

        // Assert
        jobs.ShouldBeEmpty();
        mockLogger.Verify(
            l => l.LogErrorEvent(
                It.IsAny<Exception>(),
                "job_alerts.remotive",
                "fetch_error",
                It.IsAny<(string, object?)[]>()),
            Times.Once);
    }
}
