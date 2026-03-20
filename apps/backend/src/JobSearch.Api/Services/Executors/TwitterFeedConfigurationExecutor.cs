using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using ConfigurationEntity = JobSearch.Data.Models.Configuration;

namespace JobSearch.Api.Services.Executors;

/// <summary>
/// Executor for Twitter/X Feed navigation and interactions.
/// Processes tweets in the feed and performs configured actions (like, reply, retweet, quote tweet).
/// </summary>
public class TwitterFeedConfigurationExecutor(
    ApplicationDbContext dbContext,
    IStructuredLogger<TwitterFeedConfigurationExecutor> logger) : IConfigurationExecutor
{
    public async Task<ExecutionResult> ExecuteAsync(Process process, CancellationToken cancellationToken)
    {
        var configuration = process.Configuration;

        try
        {
            var feedConfig = await LoadConfigurationAsync(configuration.Id, cancellationToken);
            if (feedConfig == null)
            {
                return new ExecutionResult(false, Error: "Twitter Feed configuration not found");
            }

            LogExecutionStart(configuration, feedConfig);

            // TODO: Implement Twitter/X feed processing
            // This could use:
            // 1. Twitter API v2 with OAuth 2.0
            // 2. Browser automation similar to LinkedIn
            // 3. A combination of both

            var summary = "Twitter Feed executor is currently under development. " +
                          "Configuration loaded successfully. " +
                          $"Include keywords: {string.Join(", ", feedConfig.IncludeKeywords)}. " +
                          $"Exclude keywords: {string.Join(", ", feedConfig.ExcludeKeywords)}.";

            logger.LogInformationEvent("twitter-feed", "execution_placeholder",
                ("ConfigurationName", configuration.Name),
                ("Message", summary));

            return new ExecutionResult(true, Message: summary);
        }
        catch (Exception ex)
        {
            return HandleExecutionError(configuration, ex);
        }
    }

    private async Task<TwitterFeedConfiguration?> LoadConfigurationAsync(Guid configurationId, CancellationToken cancellationToken) =>
        await dbContext.TwitterFeedConfigurations
            .Include(c => c.ActionFilters)
            .FirstOrDefaultAsync(c => c.ConfigurationId == configurationId, cancellationToken);

    private void LogExecutionStart(ConfigurationEntity configuration, TwitterFeedConfiguration feedConfig) =>
        logger.LogInformationEvent("twitter-feed", "starting_execution",
            ("ConfigurationName", configuration.Name),
            ("CustomSearchUrl", feedConfig.CustomSearchUrl ?? "(default feed)"),
            ("LikeEnabled", feedConfig.LikeEnabled),
            ("ReplyEnabled", feedConfig.ReplyEnabled),
            ("RetweetEnabled", feedConfig.RetweetEnabled),
            ("QuoteTweetEnabled", feedConfig.QuoteTweetEnabled),
            ("MaxLikesPerSession", feedConfig.MaxLikesPerSession),
            ("IncludeKeywords", string.Join(", ", feedConfig.IncludeKeywords)),
            ("ExcludeKeywords", string.Join(", ", feedConfig.ExcludeKeywords)));

    private ExecutionResult HandleExecutionError(ConfigurationEntity configuration, Exception ex)
    {
        logger.LogErrorEvent(ex, "twitter-feed", "execution_error",
            ("ConfigurationName", configuration.Name),
            ("Error", ex.Message));

        return new ExecutionResult(false, Error: ex.Message);
    }
}
