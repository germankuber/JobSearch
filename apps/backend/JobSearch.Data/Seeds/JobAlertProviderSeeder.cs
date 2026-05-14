using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Data.Seeds;

public class JobAlertProviderSeeder : IDbSeeder
{
    public async Task SeedAsync(ApplicationDbContext context, CancellationToken cancellationToken = default)
    {
        var providers = new List<JobAlertProvider>
        {
            new()
            {
                Id = JobAlertProviderIds.RemoteYeahRss,
                Name = JobAlertProviderType.RemoteYeahRss,
                Description = "RemoteYeah RSS feed for remote job listings",
                Url = "https://remoteyeah.com/rss.xml",
                FetchType = JobAlertFetchType.Rss,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = JobAlertProviderIds.CryptoJobsListRss,
                Name = JobAlertProviderType.CryptoJobsListRss,
                Description = "CryptoJobsList RSS feed for crypto and web3 job listings",
                Url = "https://cryptojobslist.com/jobs.rss",
                FetchType = JobAlertFetchType.Rss,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = JobAlertProviderIds.WeWorkRemotelyRss,
                Name = JobAlertProviderType.WeWorkRemotelyRss,
                Description = "WeWorkRemotely RSS feed for remote job listings",
                Url = "https://weworkremotely.com/remote-jobs.rss",
                FetchType = JobAlertFetchType.Rss,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = JobAlertProviderIds.RemoteOKApi,
                Name = JobAlertProviderType.RemoteOKApi,
                Description = "RemoteOK JSON API for remote job listings",
                Url = "https://remoteok.com/api",
                FetchType = JobAlertFetchType.Api,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = JobAlertProviderIds.RemotiveApi,
                Name = JobAlertProviderType.RemotiveApi,
                Description = "Remotive JSON API for remote software development jobs",
                Url = "https://remotive.com/api/remote-jobs?category=software-dev",
                FetchType = JobAlertFetchType.Api,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = JobAlertProviderIds.HireWeb3Rss,
                Name = JobAlertProviderType.HireWeb3Rss,
                Description = "HireWeb3 RSS feed for crypto, web3 and blockchain job listings",
                Url = "https://hireweb3.io/job/rss",
                FetchType = JobAlertFetchType.Rss,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = JobAlertProviderIds.Web3CareerScraping,
                Name = JobAlertProviderType.Web3CareerScraping,
                Description = "Web3.career scraping for web3 and blockchain job listings",
                Url = "https://web3.career/remote-jobs",
                FetchType = JobAlertFetchType.Scraping,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = JobAlertProviderIds.LinkedInGuestApi,
                Name = JobAlertProviderType.LinkedInGuestApi,
                Description = "LinkedIn public guest API for job search results (no login required)",
                Url = "https://www.linkedin.com/jobs-guest/jobs/api/seeMoreJobPostings/search",
                FetchType = JobAlertFetchType.Api,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        var existingIds = await context.JobAlertProviders
            .AsNoTracking()
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

        var providersToAdd = providers
            .Where(p => !existingIds.Contains(p.Id))
            .ToList();

        if (providersToAdd.Count > 0)
        {
            await context.JobAlertProviders.AddRangeAsync(providersToAdd, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
