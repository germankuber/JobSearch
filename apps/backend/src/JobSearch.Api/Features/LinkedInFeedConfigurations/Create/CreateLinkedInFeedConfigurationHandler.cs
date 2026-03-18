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
        // Validate CustomSearchUrl if provided
        if (!string.IsNullOrWhiteSpace(request.CustomSearchUrl) &&
            !request.CustomSearchUrl.Contains("linkedin", StringComparison.OrdinalIgnoreCase))
        {
            return Results.BadRequest("CustomSearchUrl must be a LinkedIn URL (must contain 'linkedin')");
        }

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
            CommentOnBestResponse = request.CommentOnBestResponse,
            ShareEnabled = request.ShareEnabled,
            ShareMode = request.ShareMode,
            ShareWithCommentEnabled = request.ShareWithCommentEnabled,
            ShareWithCommentMode = request.ShareWithCommentMode,
            MaxLikesPerSession = request.MaxLikesPerSession,
            MaxCommentsPerSession = request.MaxCommentsPerSession,
            MaxSharesPerSession = request.MaxSharesPerSession,
            MaxPostsToProcess = request.MaxPostsToProcess,
            MaxInteractionsPerAuthor = request.MaxInteractionsPerAuthor,
            AuthorInteractionWindowMinutes = request.AuthorInteractionWindowMinutes,
            CustomSearchUrl = request.CustomSearchUrl,
            CommentTemplates = request.CommentTemplates ?? [],
            ShareWithCommentTemplates = request.ShareWithCommentTemplates ?? [],
            AiFilteringEnabled = request.AiFilteringEnabled,
            AiFilteringInstructions = request.AiFilteringInstructions,
            AiFilteringThreshold = request.AiFilteringThreshold,
            AiFilteringLikeEnabled = request.AiFilteringLikeEnabled,
            AiFilteringLikeInstructions = request.AiFilteringLikeInstructions,
            AiFilteringCommentEnabled = request.AiFilteringCommentEnabled,
            AiFilteringCommentInstructions = request.AiFilteringCommentInstructions,
            AiFilteringShareEnabled = request.AiFilteringShareEnabled,
            AiFilteringShareInstructions = request.AiFilteringShareInstructions,
            AiFilteringShareWithCommentEnabled = request.AiFilteringShareWithCommentEnabled,
            AiFilteringShareWithCommentInstructions = request.AiFilteringShareWithCommentInstructions,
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
            feedConfiguration.CommentOnBestResponse,
            feedConfiguration.ShareEnabled,
            feedConfiguration.ShareMode,
            feedConfiguration.ShareWithCommentEnabled,
            feedConfiguration.ShareWithCommentMode,
            feedConfiguration.MaxLikesPerSession,
            feedConfiguration.MaxCommentsPerSession,
            feedConfiguration.MaxSharesPerSession,
            feedConfiguration.MaxPostsToProcess,
            feedConfiguration.MaxInteractionsPerAuthor,
            feedConfiguration.AuthorInteractionWindowMinutes,
            feedConfiguration.CustomSearchUrl,
            feedConfiguration.CommentTemplates,
            feedConfiguration.ShareWithCommentTemplates,
            feedConfiguration.AiFilteringEnabled,
            feedConfiguration.AiFilteringInstructions,
            feedConfiguration.AiFilteringThreshold,
            feedConfiguration.AiFilteringLikeEnabled,
            feedConfiguration.AiFilteringLikeInstructions,
            feedConfiguration.AiFilteringCommentEnabled,
            feedConfiguration.AiFilteringCommentInstructions,
            feedConfiguration.AiFilteringShareEnabled,
            feedConfiguration.AiFilteringShareInstructions,
            feedConfiguration.AiFilteringShareWithCommentEnabled,
            feedConfiguration.AiFilteringShareWithCommentInstructions,
            feedConfiguration.AiCommentEnabled,
            feedConfiguration.AiCommentInstructions,
            configuration.CreatedAt);

        return Results.Created($"/api/configurations/linkedin-feed/{configuration.Id}", response);
    }
}
