import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowLeft, AtSign } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, CreateTwitterFeedConfigurationCommand, TwitterActionFilterDto, TwitterActionFilterType, FilterType } from "@/shared/api";
import { TwitterFeedConfigForm, TwitterFeedConfigFormData, ActionMinFilters } from "@/pages/configurations/twitter-feed";

// Helper to convert form min filters to API TwitterActionFilterDto array
function buildActionFilters(formData: TwitterFeedConfigFormData): TwitterActionFilterDto[] {
  const filters: TwitterActionFilterDto[] = [];

  const addFilters = (actionType: TwitterActionFilterType, minFilters: ActionMinFilters) => {
    filters.push(new TwitterActionFilterDto({
      actionType,
      filterType: FilterType.MinLikes,
      enabled: minFilters.minLikes.enabled,
      minValue: minFilters.minLikes.minValue,
      threshold: 0,
    }));
    filters.push(new TwitterActionFilterDto({
      actionType,
      filterType: FilterType.MinComments,
      enabled: minFilters.minReplies.enabled,
      minValue: minFilters.minReplies.minValue,
      threshold: 0,
    }));
  };

  addFilters(TwitterActionFilterType.Like, formData.likeMinFilters);
  addFilters(TwitterActionFilterType.Reply, formData.replyMinFilters);
  addFilters(TwitterActionFilterType.Retweet, formData.retweetMinFilters);
  addFilters(TwitterActionFilterType.QuoteTweet, formData.quoteTweetMinFilters);

  return filters;
}

export function TwitterFeedConfigPage() {
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (formData: TwitterFeedConfigFormData) => {
    setLoading(true);
    setError(null);

    try {
      const command = new CreateTwitterFeedConfigurationCommand({
        name: formData.name,
        description: formData.description || undefined,
        customSearchUrl: formData.customSearchUrl || undefined,
        includeKeywords: formData.includeKeywords,
        excludeKeywords: formData.excludeKeywords,
        likeEnabled: formData.likeEnabled,
        likeMode: formData.likeMode,
        replyEnabled: formData.replyEnabled,
        replyMode: formData.replyMode,
        retweetEnabled: formData.retweetEnabled,
        retweetMode: formData.retweetMode,
        quoteTweetEnabled: formData.quoteTweetEnabled,
        quoteTweetMode: formData.quoteTweetMode,
        maxLikesPerSession: formData.maxLikesPerSession,
        maxRepliesPerSession: formData.maxRepliesPerSession,
        maxRetweetsPerSession: formData.maxRetweetsPerSession,
        maxPostsToProcess: formData.maxPostsToProcess,
        maxInteractionsPerAuthor: formData.maxInteractionsPerAuthor,
        authorInteractionWindowMinutes: formData.authorInteractionWindowMinutes,
        aiFilteringEnabled: formData.aiFilteringEnabled,
        aiFilteringInstructions: formData.aiFilteringInstructions || undefined,
        aiFilteringThreshold: formData.aiFilteringThreshold,
        aiFilteringLikeEnabled: formData.aiFilteringLikeEnabled,
        aiFilteringLikeInstructions: formData.aiFilteringLikeInstructions || undefined,
        aiFilteringReplyEnabled: formData.aiFilteringReplyEnabled,
        aiFilteringReplyInstructions: formData.aiFilteringReplyInstructions || undefined,
        aiFilteringRetweetEnabled: formData.aiFilteringRetweetEnabled,
        aiFilteringRetweetInstructions: formData.aiFilteringRetweetInstructions || undefined,
        aiFilteringQuoteTweetEnabled: formData.aiFilteringQuoteTweetEnabled,
        aiFilteringQuoteTweetInstructions: formData.aiFilteringQuoteTweetInstructions || undefined,
        aiReplyEnabled: formData.aiReplyEnabled,
        aiReplyInstructions: formData.aiReplyInstructions || undefined,
        actionFilters: buildActionFilters(formData),
      });

      await apiClient.createTwitterFeedConfiguration(command);
      navigate("/feeds");
    } catch (err) {
      setError("Error al crear la configuracion");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-4">
        <Button
          variant="ghost"
          size="icon"
          onClick={() => navigate("/configurations/new")}
        >
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-blue-500/20">
            <AtSign className="h-5 w-5 text-blue-500" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Nueva Configuracion de Feed Twitter</h1>
            <p className="text-sm text-muted-foreground">
              Configura las acciones automaticas para el feed de Twitter/X
            </p>
          </div>
        </div>
      </div>

      <TwitterFeedConfigForm
        onSubmit={handleSubmit}
        onCancel={() => navigate("/feeds")}
        submitLabel="Crear Configuracion"
        loading={loading}
        error={error}
      />
    </div>
  );
}
