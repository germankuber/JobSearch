namespace JobSearch.BackgroundServices.JobAlerts;

public class JobAlertsSettings
{
    public const string SectionName = "JobAlerts";

    /// <summary>
    /// Polling interval for RSS and API providers (in minutes)
    /// </summary>
    public int PollingIntervalMinutes { get; set; } = 10;

    /// <summary>
    /// Polling interval for Scraping providers (in hours)
    /// </summary>
    public int ScrapingPollingIntervalHours { get; set; } = 24;

    /// <summary>
    /// Maximum age of jobs to fetch from scraping providers (in days).
    /// Pagination stops when jobs older than this are found.
    /// </summary>
    public int ScrapingMaxJobAgeDays { get; set; } = 20;

    public int ProcessingWorkerCount { get; set; } = 2;
}
