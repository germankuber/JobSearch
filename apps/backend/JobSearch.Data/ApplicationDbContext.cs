using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Provider> Providers { get; set; }
    public DbSet<Configuration> Configurations { get; set; }
    public DbSet<LinkedinConfiguration> LinkedinConfigurations { get; set; }
    public DbSet<LinkedInFeedConfiguration> LinkedInFeedConfigurations { get; set; }
    public DbSet<Process> Processes { get; set; }
    public DbSet<AppliedJob> AppliedJobs { get; set; }
    public DbSet<FormQuestion> FormQuestions { get; set; }
    public DbSet<AppliedJobQuestion> AppliedJobQuestions { get; set; }
    public DbSet<LinkedInProcessedFeedPost> LinkedInProcessedFeedPosts { get; set; }
    public DbSet<LinkedInFeedAuthorAction> LinkedInFeedAuthorActions { get; set; }
    public DbSet<RemoteYeahConfiguration> RemoteYeahConfigurations { get; set; }
    public DbSet<SearchFilter> SearchFilters { get; set; }
    public DbSet<GlobalConfiguration> GlobalConfigurations { get; set; }
    public DbSet<RewriteConfiguration> RewriteConfigurations { get; set; }
    public DbSet<Resume> Resumes { get; set; }
    public DbSet<LinkedInPublishConfiguration> LinkedInPublishConfigurations { get; set; }
    public DbSet<LinkedInPublishLink> LinkedInPublishLinks { get; set; }
    public DbSet<ActionFilter> ActionFilters { get; set; }
    public DbSet<TwitterFeedConfiguration> TwitterFeedConfigurations { get; set; }
    public DbSet<TwitterProcessedPost> TwitterProcessedPosts { get; set; }
    public DbSet<TwitterFeedAuthorAction> TwitterFeedAuthorActions { get; set; }
    public DbSet<TwitterActionFilter> TwitterActionFilters { get; set; }

    // Job Alerts
    public DbSet<JobAlertProvider> JobAlertProviders { get; set; }
    public DbSet<JobAlertConfiguration> JobAlertConfigurations { get; set; }
    public DbSet<JobAlertConfigurationProvider> JobAlertConfigurationProviders { get; set; }
    public DbSet<JobOffer> JobOffers { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        var isInMemory = Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory";

        if (!isInMemory)
        {
            builder.HasPostgresExtension("vector");
        }

        // Configure ProviderType enum to be stored as string
        builder.Entity<Provider>()
            .Property(p => p.Name)
            .HasConversion<string>();

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
