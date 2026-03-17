using JobSearch.Api.Interfaces;
using JobSearch.Data;
using JobSearch.Data.Models;
using ConfigurationEntity = JobSearch.Data.Models.Configuration;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.Create;

public class CreateLinkedInFeedConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<CreateLinkedInFeedConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(CreateLinkedInFeedConfigurationCommand request, CancellationToken cancellationToken)
    {
        var configuration = new ConfigurationEntity
        {
            Id = Guid.NewGuid(),
            ProviderId = ProviderIds.LinkedInFeed,
            Name = request.Name,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow
        };

        var feedConfiguration = new LinkedInFeedConfiguration
        {
            Id = Guid.NewGuid(),
            ConfigurationId = configuration.Id,
            IncludeKeywords = request.IncludeKeywords ?? [],
            ExcludeKeywords = request.ExcludeKeywords ?? [],
            LikeEnabled = request.LikeEnabled,
            LikeMode = request.LikeMode,
            CommentEnabled = request.CommentEnabled,
            CommentMode = request.CommentMode,
            ShareEnabled = request.ShareEnabled,
            ShareMode = request.ShareMode,
            ShareWithCommentEnabled = request.ShareWithCommentEnabled,
            ShareWithCommentMode = request.ShareWithCommentMode,
            MaxLikesPerSession = request.MaxLikesPerSession,
            MaxCommentsPerSession = request.MaxCommentsPerSession,
            MaxSharesPerSession = request.MaxSharesPerSession,
            MaxPostsToProcess = request.MaxPostsToProcess,
            CommentTemplates = request.CommentTemplates ?? [],
            ShareWithCommentTemplates = request.ShareWithCommentTemplates ?? [],
            AiFilteringEnabled = request.AiFilteringEnabled,
            AiFilteringInstructions = request.AiFilteringInstructions,
            AiFilteringThreshold = request.AiFilteringThreshold,
            AiCommentEnabled = request.AiCommentEnabled,
            AiCommentInstructions = request.AiCommentInstructions
        };

        dbContext.Configurations.Add(configuration);
        dbContext.LinkedInFeedConfigurations.Add(feedConfiguration);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new CreateLinkedInFeedConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Description,
            feedConfiguration.IncludeKeywords,
            feedConfiguration.ExcludeKeywords,
            feedConfiguration.LikeEnabled,
            feedConfiguration.LikeMode,
            feedConfiguration.CommentEnabled,
            feedConfiguration.CommentMode,
            feedConfiguration.ShareEnabled,
            feedConfiguration.ShareMode,
            feedConfiguration.ShareWithCommentEnabled,
            feedConfiguration.ShareWithCommentMode,
            feedConfiguration.MaxLikesPerSession,
            feedConfiguration.MaxCommentsPerSession,
            feedConfiguration.MaxSharesPerSession,
            feedConfiguration.MaxPostsToProcess,
            feedConfiguration.CommentTemplates,
            feedConfiguration.ShareWithCommentTemplates,
            feedConfiguration.AiFilteringEnabled,
            feedConfiguration.AiFilteringInstructions,
            feedConfiguration.AiFilteringThreshold,
            feedConfiguration.AiCommentEnabled,
            feedConfiguration.AiCommentInstructions,
            configuration.CreatedAt);

        return Results.Created($"/api/configurations/linkedin-feed/{configuration.Id}", response);
    }
}
