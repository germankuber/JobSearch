namespace JobSearch.BackgroundServices.JobAlerts;

public class JobAlertsSettings
{
    public const string SectionName = "JobAlerts";

    public int PollingIntervalMinutes { get; set; } = 10;
    public int ProcessingWorkerCount { get; set; } = 2;
}
