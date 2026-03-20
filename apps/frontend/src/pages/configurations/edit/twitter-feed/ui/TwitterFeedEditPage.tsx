import { useState, useEffect } from "react";
import { useParams, useNavigate } from "react-router-dom";
import { ArrowLeft, AtSign, Loader2 } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, UpdateTwitterFeedConfigurationCommand, TwitterActionFilterDto, TwitterActionFilterType, FilterType, ActionExecutionMode } from "@/shared/api";
import { TwitterFeedConfigForm, TwitterFeedConfigFormData, ActionMinFilters, defaultFormData } from "@/pages/configurations/twitter-feed";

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

// Helper to convert API action filters to form min filters
function parseActionFilters(
  actionFilters: TwitterActionFilterDto[] | undefined,
  actionType: TwitterActionFilterType
): ActionMinFilters {
  const minLikes = actionFilters?.find(
    (f) => f.actionType === actionType && f.filterType === FilterType.MinLikes
  );
  const minReplies = actionFilters?.find(
    (f) => f.actionType === actionType && f.filterType === FilterType.MinComments
  );

  return {
    minLikes: {
      enabled: minLikes?.enabled ?? false,
      minValue: minLikes?.minValue ?? 0,
    },
    minReplies: {
      enabled: minReplies?.enabled ?? false,
      minValue: minReplies?.minValue ?? 0,
    },
  };
}

export function TwitterFeedEditPage() {
  const { configurationId } = useParams<{ configurationId: string }>();
  const navigate = useNavigate();
  const [initialData, setInitialData] = useState<TwitterFeedConfigFormData | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const loadConfiguration = async () => {
      if (!configurationId) return;

      try {
        const response = await apiClient.getTwitterFeedConfiguration(configurationId);
        setInitialData({
          name: response.name || "",
          description: response.description || "",
          customSearchUrl: response.customSearchUrl || "",
          includeKeywords: response.includeKeywords || [],
          excludeKeywords: response.excludeKeywords || [],
          likeEnabled: response.likeEnabled ?? true,
          likeMode: response.likeMode ?? ActionExecutionMode.RequireApproval,
          replyEnabled: response.replyEnabled ?? false,
          replyMode: response.replyMode ?? ActionExecutionMode.RequireApproval,
          retweetEnabled: response.retweetEnabled ?? false,
          retweetMode: response.retweetMode ?? ActionExecutionMode.RequireApproval,
          quoteTweetEnabled: response.quoteTweetEnabled ?? false,
          quoteTweetMode: response.quoteTweetMode ?? ActionExecutionMode.RequireApproval,
          maxLikesPerSession: response.maxLikesPerSession ?? 10,
          maxRepliesPerSession: response.maxRepliesPerSession ?? 5,
          maxRetweetsPerSession: response.maxRetweetsPerSession ?? 3,
          maxPostsToProcess: response.maxPostsToProcess ?? 100,
          maxInteractionsPerAuthor: response.maxInteractionsPerAuthor ?? 3,
          authorInteractionWindowMinutes: response.authorInteractionWindowMinutes ?? 10,
          aiFilteringEnabled: response.aiFilteringEnabled ?? false,
          aiFilteringInstructions: response.aiFilteringInstructions || "",
          aiFilteringThreshold: response.aiFilteringThreshold ?? 70,
          aiFilteringLikeEnabled: response.aiFilteringLikeEnabled ?? false,
          aiFilteringLikeInstructions: response.aiFilteringLikeInstructions || "",
          aiFilteringReplyEnabled: response.aiFilteringReplyEnabled ?? false,
          aiFilteringReplyInstructions: response.aiFilteringReplyInstructions || "",
          aiFilteringRetweetEnabled: response.aiFilteringRetweetEnabled ?? false,
          aiFilteringRetweetInstructions: response.aiFilteringRetweetInstructions || "",
          aiFilteringQuoteTweetEnabled: response.aiFilteringQuoteTweetEnabled ?? false,
          aiFilteringQuoteTweetInstructions: response.aiFilteringQuoteTweetInstructions || "",
          aiReplyEnabled: response.aiReplyEnabled ?? false,
          aiReplyInstructions: response.aiReplyInstructions || "",
          likeMinFilters: parseActionFilters(response.actionFilters, TwitterActionFilterType.Like),
          replyMinFilters: parseActionFilters(response.actionFilters, TwitterActionFilterType.Reply),
          retweetMinFilters: parseActionFilters(response.actionFilters, TwitterActionFilterType.Retweet),
          quoteTweetMinFilters: parseActionFilters(response.actionFilters, TwitterActionFilterType.QuoteTweet),
        });
      } catch (err) {
        setError("Error al cargar la configuracion");
        console.error(err);
      } finally {
        setLoading(false);
      }
    };

    loadConfiguration();
  }, [configurationId]);

  const handleSubmit = async (formData: TwitterFeedConfigFormData) => {
    if (!configurationId) return;

    setSaving(true);
    setError(null);

    try {
      const command = new UpdateTwitterFeedConfigurationCommand({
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

      await apiClient.updateTwitterFeedConfiguration(configurationId, command);
      navigate("/feeds");
    } catch (err) {
      setError("Error al actualizar la configuracion");
      console.error(err);
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center h-64">
        <Loader2 className="h-8 w-8 animate-spin" />
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-4">
        <Button
          variant="ghost"
          size="icon"
          onClick={() => navigate("/feeds")}
        >
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-blue-500/20">
            <AtSign className="h-5 w-5 text-blue-500" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Editar Configuracion de Feed Twitter</h1>
            <p className="text-sm text-muted-foreground">
              Modifica las acciones automaticas para el feed de Twitter/X
            </p>
          </div>
        </div>
      </div>

      <TwitterFeedConfigForm
        initialData={initialData || defaultFormData}
        onSubmit={handleSubmit}
        onCancel={() => navigate("/feeds")}
        submitLabel="Guardar Cambios"
        loading={saving}
        error={error}
      />
    </div>
  );
}
