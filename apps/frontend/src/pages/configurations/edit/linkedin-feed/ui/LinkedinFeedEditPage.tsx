import { useState, useEffect } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, Loader2, Rss, History } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, UpdateLinkedInFeedConfigurationCommand, ActionExecutionMode, ActionFilterDto, ActionFilterType, FilterType } from "@/shared/api";
import { LinkedinFeedConfigForm, LinkedinFeedConfigFormData, defaultFormData, ActionMinFilters } from "@/pages/configurations/linkedin-feed/ui/LinkedinFeedConfigForm";

// Helper to extract min filters from API response for a specific action
function extractMinFilters(actionFilters: ActionFilterDto[] | undefined, actionType: ActionFilterType): ActionMinFilters {
  const filters = actionFilters ?? [];
  const minLikesFilter = filters.find(f => f.actionType === actionType && f.filterType === FilterType.MinLikes);
  const minCommentsFilter = filters.find(f => f.actionType === actionType && f.filterType === FilterType.MinComments);
  return {
    minLikes: {
      enabled: minLikesFilter?.enabled ?? false,
      minValue: minLikesFilter?.minValue ?? 0,
    },
    minComments: {
      enabled: minCommentsFilter?.enabled ?? false,
      minValue: minCommentsFilter?.minValue ?? 0,
    },
  };
}

// Helper to convert form min filters to API ActionFilterDto array
// Always sends all filters (enabled or disabled) so backend doesn't delete disabled filters
function buildActionFilters(formData: LinkedinFeedConfigFormData): ActionFilterDto[] {
  const filters: ActionFilterDto[] = [];

  const addFilters = (actionType: ActionFilterType, minFilters: ActionMinFilters) => {
    // Always add both filter types, regardless of enabled state
    filters.push(new ActionFilterDto({
      actionType,
      filterType: FilterType.MinLikes,
      enabled: minFilters.minLikes.enabled,
      minValue: minFilters.minLikes.minValue,
      threshold: 0,
    }));
    filters.push(new ActionFilterDto({
      actionType,
      filterType: FilterType.MinComments,
      enabled: minFilters.minComments.enabled,
      minValue: minFilters.minComments.minValue,
      threshold: 0,
    }));
  };

  addFilters(ActionFilterType.Like, formData.likeMinFilters);
  addFilters(ActionFilterType.Comment, formData.commentMinFilters);
  addFilters(ActionFilterType.Share, formData.shareMinFilters);
  addFilters(ActionFilterType.ShareWithComment, formData.shareWithCommentMinFilters);

  return filters;
}

export function LinkedinFeedEditPage() {
  const navigate = useNavigate();
  const { configurationId } = useParams<{ configurationId: string }>();
  const [loading, setLoading] = useState(false);
  const [loadingData, setLoadingData] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [initialData, setInitialData] = useState<LinkedinFeedConfigFormData>(defaultFormData);

  useEffect(() => {
    const loadConfiguration = async () => {
      if (!configurationId) return;

      try {
        const response = await apiClient.getLinkedInFeedConfiguration(configurationId);
        setInitialData({
          name: response.name ?? "",
          description: response.description ?? "",
          customSearchUrl: response.customSearchUrl ?? "",
          includeKeywords: response.includeKeywords ?? [],
          excludeKeywords: response.excludeKeywords ?? [],
          likeEnabled: response.likeEnabled ?? true,
          likeMode: response.likeMode ?? ActionExecutionMode.RequireApproval,
          commentEnabled: response.commentEnabled ?? false,
          commentMode: response.commentMode ?? ActionExecutionMode.RequireApproval,
          commentOnBestResponse: response.commentOnBestResponse ?? false,
          shareEnabled: response.shareEnabled ?? false,
          shareMode: response.shareMode ?? ActionExecutionMode.RequireApproval,
          shareWithCommentEnabled: response.shareWithCommentEnabled ?? false,
          shareWithCommentMode: response.shareWithCommentMode ?? ActionExecutionMode.RequireApproval,
          maxLikesPerSession: response.maxLikesPerSession ?? 10,
          maxCommentsPerSession: response.maxCommentsPerSession ?? 5,
          maxSharesPerSession: response.maxSharesPerSession ?? 3,
          maxPostsToProcess: response.maxPostsToProcess ?? 100,
          maxInteractionsPerAuthor: response.maxInteractionsPerAuthor ?? 3,
          authorInteractionWindowMinutes: response.authorInteractionWindowMinutes ?? 10,
          aiFilteringEnabled: response.aiFilteringEnabled ?? false,
          aiFilteringInstructions: response.aiFilteringInstructions ?? "",
          aiFilteringThreshold: response.aiFilteringThreshold ?? 70,
          aiFilteringLikeEnabled: response.aiFilteringLikeEnabled ?? false,
          aiFilteringLikeInstructions: response.aiFilteringLikeInstructions ?? "",
          aiFilteringCommentEnabled: response.aiFilteringCommentEnabled ?? false,
          aiFilteringCommentInstructions: response.aiFilteringCommentInstructions ?? "",
          aiFilteringShareEnabled: response.aiFilteringShareEnabled ?? false,
          aiFilteringShareInstructions: response.aiFilteringShareInstructions ?? "",
          aiFilteringShareWithCommentEnabled: response.aiFilteringShareWithCommentEnabled ?? false,
          aiFilteringShareWithCommentInstructions: response.aiFilteringShareWithCommentInstructions ?? "",
          aiCommentEnabled: response.aiCommentEnabled ?? false,
          aiCommentInstructions: response.aiCommentInstructions ?? "",
          aiShareWithCommentEnabled: response.aiShareWithCommentEnabled ?? false,
          aiShareWithCommentInstructions: response.aiShareWithCommentInstructions ?? "",
          likeMinFilters: extractMinFilters(response.actionFilters, ActionFilterType.Like),
          commentMinFilters: extractMinFilters(response.actionFilters, ActionFilterType.Comment),
          shareMinFilters: extractMinFilters(response.actionFilters, ActionFilterType.Share),
          shareWithCommentMinFilters: extractMinFilters(response.actionFilters, ActionFilterType.ShareWithComment),
        });
      } catch (err) {
        setError("Error al cargar la configuracion");
        console.error(err);
      } finally {
        setLoadingData(false);
      }
    };

    loadConfiguration();
  }, [configurationId]);

  const handleSubmit = async (formData: LinkedinFeedConfigFormData) => {
    if (!configurationId) return;

    setLoading(true);
    setError(null);

    try {
      const command = new UpdateLinkedInFeedConfigurationCommand({
        id: configurationId,
        name: formData.name,
        description: formData.description || undefined,
        customSearchUrl: formData.customSearchUrl || undefined,
        includeKeywords: formData.includeKeywords,
        excludeKeywords: formData.excludeKeywords,
        likeEnabled: formData.likeEnabled,
        likeMode: formData.likeMode,
        commentEnabled: formData.commentEnabled,
        commentMode: formData.commentMode,
        commentOnBestResponse: formData.commentOnBestResponse,
        shareEnabled: formData.shareEnabled,
        shareMode: formData.shareMode,
        shareWithCommentEnabled: formData.shareWithCommentEnabled,
        shareWithCommentMode: formData.shareWithCommentMode,
        maxLikesPerSession: formData.maxLikesPerSession,
        maxCommentsPerSession: formData.maxCommentsPerSession,
        maxSharesPerSession: formData.maxSharesPerSession,
        maxPostsToProcess: formData.maxPostsToProcess,
        maxInteractionsPerAuthor: formData.maxInteractionsPerAuthor,
        authorInteractionWindowMinutes: formData.authorInteractionWindowMinutes,
        aiFilteringEnabled: formData.aiFilteringEnabled,
        aiFilteringInstructions: formData.aiFilteringInstructions || undefined,
        aiFilteringThreshold: formData.aiFilteringThreshold,
        aiFilteringLikeEnabled: formData.aiFilteringLikeEnabled,
        aiFilteringLikeInstructions: formData.aiFilteringLikeInstructions || undefined,
        aiFilteringCommentEnabled: formData.aiFilteringCommentEnabled,
        aiFilteringCommentInstructions: formData.aiFilteringCommentInstructions || undefined,
        aiFilteringShareEnabled: formData.aiFilteringShareEnabled,
        aiFilteringShareInstructions: formData.aiFilteringShareInstructions || undefined,
        aiFilteringShareWithCommentEnabled: formData.aiFilteringShareWithCommentEnabled,
        aiFilteringShareWithCommentInstructions: formData.aiFilteringShareWithCommentInstructions || undefined,
        aiCommentEnabled: formData.aiCommentEnabled,
        aiCommentInstructions: formData.aiCommentInstructions || undefined,
        aiShareWithCommentEnabled: formData.aiShareWithCommentEnabled,
        aiShareWithCommentInstructions: formData.aiShareWithCommentInstructions || undefined,
        actionFilters: buildActionFilters(formData),
      });

      await apiClient.updateLinkedInFeedConfiguration(configurationId, command);
      navigate("/feeds");
    } catch (err) {
      setError("Error al actualizar la configuracion");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  if (loadingData) {
    return (
      <div className="flex items-center justify-center py-12">
        <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-4">
          <Button
            variant="ghost"
            size="icon"
            onClick={() => navigate("/feeds")}
          >
            <ArrowLeft className="h-4 w-4" />
          </Button>
          <div className="flex items-center gap-3">
            <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-orange-500/20">
              <Rss className="h-5 w-5 text-orange-500" />
            </div>
            <div>
              <h1 className="text-2xl font-bold">Editar Configuracion de Feed LinkedIn</h1>
              <p className="text-sm text-muted-foreground">
                Modifica las acciones automaticas para el muro de LinkedIn
              </p>
            </div>
          </div>
        </div>
        <Button
          variant="outline"
          onClick={() => navigate(`/configurations/${configurationId}/actions`)}
        >
          <History className="h-4 w-4 mr-2" />
          Ver Historial
        </Button>
      </div>

      <LinkedinFeedConfigForm
        initialData={initialData}
        onSubmit={handleSubmit}
        onCancel={() => navigate("/feeds")}
        submitLabel="Guardar Cambios"
        loading={loading}
        error={error}
      />
    </div>
  );
}
