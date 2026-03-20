using JobSearch.BackgroundServices.JobAlerts.Providers;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;
using Moq;
using Shouldly;
using Xunit.Abstractions;

namespace JobSearch.Api.Tests.BackgroundServices.Providers;

/// <summary>
/// Integration tests for the Web3CareerScrapingProvider.
/// These tests verify that the Playwright-based provider can successfully
/// bypass Cloudflare protection and scrape JSON-LD job listings from web3.career.
/// Note: These tests require Playwright browsers to be installed and network access.
/// </summary>
[Trait("Category", "Integration")]
public class Web3CareerScrapingProviderIntegrationTests
{
    private const string ScrapingUrl = "https://web3.career/remote-jobs";
    private readonly ITestOutputHelper _output;

    public Web3CareerScrapingProviderIntegrationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldReturnJobOffers()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<Web3CareerScrapingProvider>>();
        var provider = new Web3CareerScrapingProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(ScrapingUrl);

        // Assert
        var jobList = jobs.ToList();
        jobList.ShouldNotBeEmpty();

        // Verify job structure
        var firstJob = jobList.First();
        firstJob.Title.ShouldNotBeNullOrWhiteSpace();
        firstJob.RawContent.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldParseJobMetadata()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<Web3CareerScrapingProvider>>();
        var provider = new Web3CareerScrapingProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(ScrapingUrl);

        // Assert
        var jobList = jobs.ToList();
        jobList.ShouldNotBeEmpty();

        // Content should contain structured information
        var firstJob = jobList.First();
        firstJob.RawContent.ShouldNotBeNullOrWhiteSpace();
        firstJob.RawContent!.ShouldContain("Title:");

        // Category should be Web3 for all jobs
        jobList.All(j => j.Category == "Web3").ShouldBeTrue();
    }

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldExtractCompanyAndSalary()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<Web3CareerScrapingProvider>>();
        var provider = new Web3CareerScrapingProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(ScrapingUrl);

        // Assert
        var jobList = jobs.ToList();
        jobList.ShouldNotBeEmpty();

        // At least some jobs should have company info
        var jobsWithCompany = jobList.Where(j => !string.IsNullOrWhiteSpace(j.Company)).ToList();
        jobsWithCompany.ShouldNotBeEmpty();

        // Content should include salary info for some jobs
        var jobsWithSalary = jobList.Where(j => j.RawContent!.Contains("Salary:")).ToList();
        jobsWithSalary.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task FetchAsync_FromRealUrl_ShouldPrintFirstTwoOffers()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<Web3CareerScrapingProvider>>();
        var provider = new Web3CareerScrapingProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync(ScrapingUrl);
        var jobList = jobs.ToList();

        // Print first 2 offers
        _output.WriteLine($"\n=== Web3.career - Total Jobs Found: {jobList.Count} ===\n");

        foreach (var job in jobList.Take(2))
        {
            _output.WriteLine("═".PadRight(80, '═'));
            _output.WriteLine($"TITLE: {job.Title}");
            _output.WriteLine($"COMPANY: {job.Company ?? "N/A"}");
            _output.WriteLine($"LOCATION: {job.Location ?? "N/A"}");
            _output.WriteLine($"CATEGORY: {job.Category ?? "N/A"}");
            _output.WriteLine($"PUBLISHED: {job.PublishedAt:yyyy-MM-dd}");
            _output.WriteLine("═".PadRight(80, '═'));
            _output.WriteLine("");
            _output.WriteLine("FULL CONTENT:");
            _output.WriteLine(job.RawContent ?? "N/A");
            _output.WriteLine("");
            _output.WriteLine("");
        }

        // Assert
        jobList.Count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void ProviderType_ShouldBeWeb3CareerScraping()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<Web3CareerScrapingProvider>>();
        var provider = new Web3CareerScrapingProvider(mockLogger.Object);

        // Assert
        provider.ProviderType.ShouldBe(JobAlertProviderType.Web3CareerScraping);
    }

    [Fact]
    public async Task FetchAsync_WithInvalidUrl_ShouldReturnEmptyAndLogError()
    {
        // Arrange
        var mockLogger = new Mock<IStructuredLogger<Web3CareerScrapingProvider>>();
        var provider = new Web3CareerScrapingProvider(mockLogger.Object);

        // Act
        var jobs = await provider.FetchAsync("https://invalid-url-that-does-not-exist.example.com/jobs");

        // Assert
        jobs.ShouldBeEmpty();
        mockLogger.Verify(
            l => l.LogErrorEvent(
                It.IsAny<Exception>(),
                "job_alerts.web3career",
                "fetch_error",
                It.IsAny<(string, object?)[]>()),
            Times.Once);
    }
}
