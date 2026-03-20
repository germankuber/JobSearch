import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowLeft, Rss } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, CreateLinkedInFeedConfigurationCommand, ActionFilterDto, ActionFilterType, FilterType } from "@/shared/api";
import { LinkedinFeedConfigForm, LinkedinFeedConfigFormData, ActionMinFilters } from "@/pages/configurations/linkedin-feed/ui/LinkedinFeedConfigForm";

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

export function LinkedinFeedConfigPage() {
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (formData: LinkedinFeedConfigFormData) => {
    setLoading(true);
    setError(null);

    try {
      const command = new CreateLinkedInFeedConfigurationCommand({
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

      await apiClient.createLinkedInFeedConfiguration(command);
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
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-orange-500/20">
            <Rss className="h-5 w-5 text-orange-500" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Nueva Configuracion de Feed LinkedIn</h1>
            <p className="text-sm text-muted-foreground">
              Configura las acciones automaticas para el muro de LinkedIn
            </p>
          </div>
        </div>
      </div>

      <LinkedinFeedConfigForm
        onSubmit={handleSubmit}
        onCancel={() => navigate("/feeds")}
        submitLabel="Crear Configuracion"
        loading={loading}
        error={error}
      />
    </div>
  );
}
