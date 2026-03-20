using System.Text.Json;
using System.Text.Json.Serialization;
using JobSearch.Data.Models;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.BackgroundServices.JobAlerts.Providers;

public class RemoteOKApiProvider(
    HttpClient httpClient,
    IStructuredLogger<RemoteOKApiProvider> logger) : IJobFetchProvider
{
    private const string ModuleName = "job_alerts.remoteok";

    public JobAlertProviderType ProviderType => JobAlertProviderType.RemoteOKApi;

    public async Task<IEnumerable<RawJobOffer>> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        try
        {
            logger.LogInformationEvent(ModuleName, "fetch_started", ("Url", url));

            // RemoteOK requires a User-Agent header
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; JobSearchBot/1.0)");

            var response = await httpClient.GetStringAsync(url, cancellationToken);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var apiResponse = JsonSerializer.Deserialize<List<RemoteOKJob>>(response, options);

            if (apiResponse == null || apiResponse.Count == 0)
            {
                logger.LogWarningEvent(ModuleName, "empty_response", ("Url", url));
                return [];
            }

            // First item is legal/metadata, skip it
            var jobs = apiResponse
                .Skip(1)
                .Where(j => !string.IsNullOrWhiteSpace(j.Position))
                .Select(ParseJob)
                .ToList();

            logger.LogInformationEvent(ModuleName, "fetch_completed",
                ("Url", url),
                ("JobCount", jobs.Count));

            return jobs;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, ModuleName, "fetch_error", ("Url", url));
            return [];
        }
    }

    private static RawJobOffer ParseJob(RemoteOKJob job)
    {
        var title = job.Position ?? "Untitled";
        var jobUrl = !string.IsNullOrWhiteSpace(job.Slug)
            ? $"https://remoteok.com/remote-jobs/{job.Slug}"
            : $"https://remoteok.com/remote-jobs/{job.Id}";

        var publishedAt = !string.IsNullOrWhiteSpace(job.Date)
            ? DateTime.TryParse(job.Date, out var dt) ? dt : DateTime.UtcNow
            : DateTime.UtcNow;

        var tags = job.Tags != null ? string.Join(", ", job.Tags) : null;
        var location = job.Location;

        // Build salary info if available
        string? salaryInfo = null;
        if (job.SalaryMin.HasValue || job.SalaryMax.HasValue)
        {
            var min = job.SalaryMin?.ToString("N0") ?? "?";
            var max = job.SalaryMax?.ToString("N0") ?? "?";
            salaryInfo = $"${min} - ${max}";
        }

        var fullContent = BuildFullContent(title, job.Company, location, tags, salaryInfo, job.Description);

        return new RawJobOffer(
            Title: title,
            Url: jobUrl,
            RawContent: fullContent,
            PublishedAt: publishedAt,
            Company: job.Company,
            Location: location,
            Category: null,
            Tags: tags);
    }

    private static string BuildFullContent(
        string title,
        string? company,
        string? location,
        string? tags,
        string? salary,
        string? description)
    {
        var parts = new List<string> { $"Title: {title}" };

        if (!string.IsNullOrWhiteSpace(company))
            parts.Add($"Company: {company}");

        if (!string.IsNullOrWhiteSpace(location))
            parts.Add($"Location: {location}");

        if (!string.IsNullOrWhiteSpace(tags))
            parts.Add($"Tags: {tags}");

        if (!string.IsNullOrWhiteSpace(salary))
            parts.Add($"Salary: {salary}");

        if (!string.IsNullOrWhiteSpace(description))
            parts.Add($"Description: {description}");

        return string.Join("\n", parts);
    }

    private class RemoteOKJob
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("slug")]
        public string? Slug { get; set; }

        [JsonPropertyName("company")]
        public string? Company { get; set; }

        [JsonPropertyName("position")]
        public string? Position { get; set; }

        [JsonPropertyName("tags")]
        public List<string>? Tags { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("location")]
        public string? Location { get; set; }

        [JsonPropertyName("date")]
        public string? Date { get; set; }

        [JsonPropertyName("salary_min")]
        public decimal? SalaryMin { get; set; }

        [JsonPropertyName("salary_max")]
        public decimal? SalaryMax { get; set; }
    }
}
