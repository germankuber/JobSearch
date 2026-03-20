import { useState } from "react";
import { Loader2, X, ThumbsUp, MessageSquare, Share2, Quote, Brain, Sparkles, FlaskConical, Link, Heart, Filter } from "lucide-react";
import { Button, Switch, RadioGroup, Slider } from "@/shared/ui";
import { apiClient, ActionExecutionMode, TestTwitterAiFilteringCommand, TestTwitterAiReplyCommand } from "@/shared/api";

const executionModeOptions = [
  {
    value: ActionExecutionMode.AutoExecute,
    label: "Automatico",
    description: "Ejecutar automaticamente",
  },
  {
    value: ActionExecutionMode.RequireApproval,
    label: "Requiere aprobacion",
    description: "Guardar para aprobar",
  },
];

// Min filter configuration per action
export interface MinFilterConfig {
  enabled: boolean;
  minValue: number;
}

export interface ActionMinFilters {
  minLikes: MinFilterConfig;
  minReplies: MinFilterConfig;
}

export interface TwitterFeedConfigFormData {
  name: string;
  description: string;
  customSearchUrl: string;
  includeKeywords: string[];
  excludeKeywords: string[];
  likeEnabled: boolean;
  likeMode: ActionExecutionMode;
  replyEnabled: boolean;
  replyMode: ActionExecutionMode;
  retweetEnabled: boolean;
  retweetMode: ActionExecutionMode;
  quoteTweetEnabled: boolean;
  quoteTweetMode: ActionExecutionMode;
  maxLikesPerSession: number;
  maxRepliesPerSession: number;
  maxRetweetsPerSession: number;
  maxPostsToProcess: number;
  maxInteractionsPerAuthor: number;
  authorInteractionWindowMinutes: number;
  aiFilteringEnabled: boolean;
  aiFilteringInstructions: string;
  aiFilteringThreshold: number;
  aiFilteringLikeEnabled: boolean;
  aiFilteringLikeInstructions: string;
  aiFilteringReplyEnabled: boolean;
  aiFilteringReplyInstructions: string;
  aiFilteringRetweetEnabled: boolean;
  aiFilteringRetweetInstructions: string;
  aiFilteringQuoteTweetEnabled: boolean;
  aiFilteringQuoteTweetInstructions: string;
  aiReplyEnabled: boolean;
  aiReplyInstructions: string;
  // Min filters per action
  likeMinFilters: ActionMinFilters;
  replyMinFilters: ActionMinFilters;
  retweetMinFilters: ActionMinFilters;
  quoteTweetMinFilters: ActionMinFilters;
}

const defaultMinFilters: ActionMinFilters = {
  minLikes: { enabled: false, minValue: 0 },
  minReplies: { enabled: false, minValue: 0 },
};

export const defaultFormData: TwitterFeedConfigFormData = {
  name: "",
  description: "",
  customSearchUrl: "",
  includeKeywords: [],
  excludeKeywords: [],
  likeEnabled: true,
  likeMode: ActionExecutionMode.RequireApproval,
  replyEnabled: false,
  replyMode: ActionExecutionMode.RequireApproval,
  retweetEnabled: false,
  retweetMode: ActionExecutionMode.RequireApproval,
  quoteTweetEnabled: false,
  quoteTweetMode: ActionExecutionMode.RequireApproval,
  maxLikesPerSession: 10,
  maxRepliesPerSession: 5,
  maxRetweetsPerSession: 3,
  maxPostsToProcess: 100,
  maxInteractionsPerAuthor: 3,
  authorInteractionWindowMinutes: 10,
  aiFilteringEnabled: false,
  aiFilteringInstructions: "",
  aiFilteringThreshold: 70,
  aiFilteringLikeEnabled: false,
  aiFilteringLikeInstructions: "",
  aiFilteringReplyEnabled: false,
  aiFilteringReplyInstructions: "",
  aiFilteringRetweetEnabled: false,
  aiFilteringRetweetInstructions: "",
  aiFilteringQuoteTweetEnabled: false,
  aiFilteringQuoteTweetInstructions: "",
  aiReplyEnabled: false,
  aiReplyInstructions: "",
  likeMinFilters: { ...defaultMinFilters },
  replyMinFilters: { ...defaultMinFilters },
  retweetMinFilters: { ...defaultMinFilters },
  quoteTweetMinFilters: { ...defaultMinFilters },
};

// MinFiltersSection component for rendering MinLikes and MinReplies filters
interface MinFiltersSectionProps {
  filters: ActionMinFilters;
  onChange: (filters: ActionMinFilters) => void;
}

function MinFiltersSection({ filters, onChange }: MinFiltersSectionProps) {
  return (
    <div className="pt-2 border-t space-y-2">
      <div className="flex items-center gap-2 text-xs text-muted-foreground">
        <Filter className="h-3 w-3" />
        <span>Filtros de metricas</span>
      </div>
      <div className="grid grid-cols-2 gap-2">
        {/* MinLikes Filter */}
        <div className="rounded border p-2 space-y-1">
          <div className="flex items-center gap-2">
            <Heart className="h-3 w-3 text-red-400" />
            <Switch
              checked={filters.minLikes.enabled}
              onChange={(checked) => onChange({
                ...filters,
                minLikes: { ...filters.minLikes, enabled: checked }
              })}
              label="Min Likes"
            />
          </div>
          {filters.minLikes.enabled && (
            <Slider
              value={filters.minLikes.minValue}
              onChange={(value) => onChange({
                ...filters,
                minLikes: { ...filters.minLikes, minValue: value }
              })}
              min={0}
              max={500}
              label=""
            />
          )}
        </div>
        {/* MinReplies Filter */}
        <div className="rounded border p-2 space-y-1">
          <div className="flex items-center gap-2">
            <MessageSquare className="h-3 w-3 text-blue-400" />
            <Switch
              checked={filters.minReplies.enabled}
              onChange={(checked) => onChange({
                ...filters,
                minReplies: { ...filters.minReplies, enabled: checked }
              })}
              label="Min Replies"
            />
          </div>
          {filters.minReplies.enabled && (
            <Slider
              value={filters.minReplies.minValue}
              onChange={(value) => onChange({
                ...filters,
                minReplies: { ...filters.minReplies, minValue: value }
              })}
              min={0}
              max={100}
              label=""
            />
          )}
        </div>
      </div>
    </div>
  );
}

interface TwitterFeedConfigFormProps {
  initialData?: TwitterFeedConfigFormData;
  onSubmit: (data: TwitterFeedConfigFormData) => Promise<void>;
  onCancel: () => void;
  submitLabel: string;
  loading: boolean;
  error: string | null;
}

export function TwitterFeedConfigForm({
  initialData = defaultFormData,
  onSubmit,
  onCancel,
  submitLabel,
  loading,
  error,
}: TwitterFeedConfigFormProps) {
  const [formData, setFormData] = useState<TwitterFeedConfigFormData>(initialData);
  const [includeKeywordInput, setIncludeKeywordInput] = useState("");
  const [excludeKeywordInput, setExcludeKeywordInput] = useState("");
  const [testTweetText, setTestTweetText] = useState("");
  const [testReplyText, setTestReplyText] = useState("");
  const [aiFilterResult, setAiFilterResult] = useState<string | null>(null);
  const [aiReplyResult, setAiReplyResult] = useState<string | null>(null);
  const [isTestingAi, setIsTestingAi] = useState(false);
  const [isTestingReply, setIsTestingReply] = useState(false);

  const handleAddIncludeKeyword = () => {
    if (includeKeywordInput.trim() && !formData.includeKeywords.includes(includeKeywordInput.trim())) {
      setFormData({
        ...formData,
        includeKeywords: [...formData.includeKeywords, includeKeywordInput.trim()],
      });
      setIncludeKeywordInput("");
    }
  };

  const handleAddExcludeKeyword = () => {
    if (excludeKeywordInput.trim() && !formData.excludeKeywords.includes(excludeKeywordInput.trim())) {
      setFormData({
        ...formData,
        excludeKeywords: [...formData.excludeKeywords, excludeKeywordInput.trim()],
      });
      setExcludeKeywordInput("");
    }
  };

  const handleRemoveIncludeKeyword = (keyword: string) => {
    setFormData({
      ...formData,
      includeKeywords: formData.includeKeywords.filter((k) => k !== keyword),
    });
  };

  const handleRemoveExcludeKeyword = (keyword: string) => {
    setFormData({
      ...formData,
      excludeKeywords: formData.excludeKeywords.filter((k) => k !== keyword),
    });
  };

  const handleTestAiFilter = async () => {
    if (!testTweetText.trim()) return;
    setIsTestingAi(true);
    setAiFilterResult(null);
    try {
      const response = await apiClient.testTwitterAiFiltering(
        new TestTwitterAiFilteringCommand({
          tweetText: testTweetText,
          generalInstructions: formData.aiFilteringInstructions || undefined,
          likeInstructions: formData.aiFilteringLikeInstructions || undefined,
          replyInstructions: formData.aiFilteringReplyInstructions || undefined,
          retweetInstructions: formData.aiFilteringRetweetInstructions || undefined,
          quoteTweetInstructions: formData.aiFilteringQuoteTweetInstructions || undefined,
        })
      );
      const scores = [
        response.generalScore !== undefined ? `General: ${response.generalScore}` : null,
        response.likeScore !== undefined ? `Like: ${response.likeScore}` : null,
        response.replyScore !== undefined ? `Reply: ${response.replyScore}` : null,
        response.retweetScore !== undefined ? `Retweet: ${response.retweetScore}` : null,
        response.quoteTweetScore !== undefined ? `Quote: ${response.quoteTweetScore}` : null,
      ].filter(Boolean);
      setAiFilterResult(scores.length > 0 ? scores.join(" | ") : "No scores returned");
    } catch (err) {
      setAiFilterResult("Error al probar el filtro AI");
      console.error(err);
    } finally {
      setIsTestingAi(false);
    }
  };

  const handleTestAiReply = async () => {
    if (!testReplyText.trim() || !formData.aiReplyInstructions.trim()) return;
    setIsTestingReply(true);
    setAiReplyResult(null);
    try {
      const response = await apiClient.testTwitterAiReply(
        new TestTwitterAiReplyCommand({
          tweetText: testReplyText,
          instructions: formData.aiReplyInstructions,
        })
      );
      setAiReplyResult(response.generatedReply || "No reply generated");
    } catch (err) {
      setAiReplyResult("Error al generar reply");
      console.error(err);
    } finally {
      setIsTestingReply(false);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    await onSubmit(formData);
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-6">
      {/* Basic Info */}
      <div className="rounded-lg border bg-card p-6 space-y-4">
        <h2 className="text-lg font-semibold">Informacion Basica</h2>
        <div className="space-y-4">
          <div>
            <label className="text-sm font-medium">Nombre *</label>
            <input
              type="text"
              value={formData.name}
              onChange={(e) => setFormData({ ...formData, name: e.target.value })}
              className="mt-1 w-full rounded-md border bg-background px-3 py-2"
              required
            />
          </div>
          <div>
            <label className="text-sm font-medium">Descripcion</label>
            <textarea
              value={formData.description}
              onChange={(e) => setFormData({ ...formData, description: e.target.value })}
              className="mt-1 w-full rounded-md border bg-background px-3 py-2"
              rows={2}
            />
          </div>
          <div>
            <label className="text-sm font-medium flex items-center gap-2">
              <Link className="h-4 w-4" />
              URL de busqueda personalizada
            </label>
            <input
              type="url"
              value={formData.customSearchUrl}
              onChange={(e) => setFormData({ ...formData, customSearchUrl: e.target.value })}
              className="mt-1 w-full rounded-md border bg-background px-3 py-2"
              placeholder="https://twitter.com/search?q=..."
            />
          </div>
        </div>
      </div>

      {/* Keywords */}
      <div className="rounded-lg border bg-card p-6 space-y-4">
        <h2 className="text-lg font-semibold">Keywords</h2>
        <div className="grid grid-cols-2 gap-4">
          {/* Include Keywords */}
          <div className="space-y-2">
            <label className="text-sm font-medium text-green-500">Incluir (cualquiera)</label>
            <div className="flex gap-2">
              <input
                type="text"
                value={includeKeywordInput}
                onChange={(e) => setIncludeKeywordInput(e.target.value)}
                onKeyDown={(e) => e.key === "Enter" && (e.preventDefault(), handleAddIncludeKeyword())}
                className="flex-1 rounded-md border bg-background px-3 py-2"
                placeholder="Agregar keyword..."
              />
              <Button type="button" onClick={handleAddIncludeKeyword}>+</Button>
            </div>
            <div className="flex flex-wrap gap-1">
              {formData.includeKeywords.map((keyword) => (
                <span key={keyword} className="inline-flex items-center gap-1 rounded bg-green-500/20 px-2 py-0.5 text-xs text-green-500">
                  {keyword}
                  <button type="button" onClick={() => handleRemoveIncludeKeyword(keyword)}>
                    <X className="h-3 w-3" />
                  </button>
                </span>
              ))}
            </div>
          </div>
          {/* Exclude Keywords */}
          <div className="space-y-2">
            <label className="text-sm font-medium text-red-500">Excluir</label>
            <div className="flex gap-2">
              <input
                type="text"
                value={excludeKeywordInput}
                onChange={(e) => setExcludeKeywordInput(e.target.value)}
                onKeyDown={(e) => e.key === "Enter" && (e.preventDefault(), handleAddExcludeKeyword())}
                className="flex-1 rounded-md border bg-background px-3 py-2"
                placeholder="Agregar keyword..."
              />
              <Button type="button" onClick={handleAddExcludeKeyword}>+</Button>
            </div>
            <div className="flex flex-wrap gap-1">
              {formData.excludeKeywords.map((keyword) => (
                <span key={keyword} className="inline-flex items-center gap-1 rounded bg-red-500/20 px-2 py-0.5 text-xs text-red-500">
                  {keyword}
                  <button type="button" onClick={() => handleRemoveExcludeKeyword(keyword)}>
                    <X className="h-3 w-3" />
                  </button>
                </span>
              ))}
            </div>
          </div>
        </div>
      </div>

      {/* Actions */}
      <div className="rounded-lg border bg-card p-6 space-y-4">
        <h2 className="text-lg font-semibold">Acciones</h2>
        <div className="grid grid-cols-2 gap-4">
          {/* Like */}
          <div className="rounded-lg border p-4 space-y-3">
            <div className="flex items-center justify-between">
              <div className="flex items-center gap-2">
                <ThumbsUp className="h-4 w-4 text-blue-500" />
                <span className="font-medium">Like</span>
              </div>
              <Switch
                checked={formData.likeEnabled}
                onChange={(checked) => setFormData({ ...formData, likeEnabled: checked })}
              />
            </div>
            {formData.likeEnabled && (
              <>
                <RadioGroup
                  options={executionModeOptions}
                  value={formData.likeMode}
                  onChange={(value) => setFormData({ ...formData, likeMode: value as ActionExecutionMode })}
                />
                <Slider
                  label="Max por sesion"
                  value={formData.maxLikesPerSession}
                  onChange={(value) => setFormData({ ...formData, maxLikesPerSession: value })}
                  min={1}
                  max={50}
                />
                <MinFiltersSection
                  filters={formData.likeMinFilters}
                  onChange={(filters) => setFormData({ ...formData, likeMinFilters: filters })}
                />
              </>
            )}
          </div>
          {/* Reply */}
          <div className="rounded-lg border p-4 space-y-3">
            <div className="flex items-center justify-between">
              <div className="flex items-center gap-2">
                <MessageSquare className="h-4 w-4 text-green-500" />
                <span className="font-medium">Reply</span>
              </div>
              <Switch
                checked={formData.replyEnabled}
                onChange={(checked) => setFormData({ ...formData, replyEnabled: checked })}
              />
            </div>
            {formData.replyEnabled && (
              <>
                <RadioGroup
                  options={executionModeOptions}
                  value={formData.replyMode}
                  onChange={(value) => setFormData({ ...formData, replyMode: value as ActionExecutionMode })}
                />
                <Slider
                  label="Max por sesion"
                  value={formData.maxRepliesPerSession}
                  onChange={(value) => setFormData({ ...formData, maxRepliesPerSession: value })}
                  min={1}
                  max={20}
                />
                <MinFiltersSection
                  filters={formData.replyMinFilters}
                  onChange={(filters) => setFormData({ ...formData, replyMinFilters: filters })}
                />
              </>
            )}
          </div>
          {/* Retweet */}
          <div className="rounded-lg border p-4 space-y-3">
            <div className="flex items-center justify-between">
              <div className="flex items-center gap-2">
                <Share2 className="h-4 w-4 text-purple-500" />
                <span className="font-medium">Retweet</span>
              </div>
              <Switch
                checked={formData.retweetEnabled}
                onChange={(checked) => setFormData({ ...formData, retweetEnabled: checked })}
              />
            </div>
            {formData.retweetEnabled && (
              <>
                <RadioGroup
                  options={executionModeOptions}
                  value={formData.retweetMode}
                  onChange={(value) => setFormData({ ...formData, retweetMode: value as ActionExecutionMode })}
                />
                <Slider
                  label="Max por sesion"
                  value={formData.maxRetweetsPerSession}
                  onChange={(value) => setFormData({ ...formData, maxRetweetsPerSession: value })}
                  min={1}
                  max={20}
                />
                <MinFiltersSection
                  filters={formData.retweetMinFilters}
                  onChange={(filters) => setFormData({ ...formData, retweetMinFilters: filters })}
                />
              </>
            )}
          </div>
          {/* Quote Tweet */}
          <div className="rounded-lg border p-4 space-y-3">
            <div className="flex items-center justify-between">
              <div className="flex items-center gap-2">
                <Quote className="h-4 w-4 text-orange-500" />
                <span className="font-medium">Quote Tweet</span>
              </div>
              <Switch
                checked={formData.quoteTweetEnabled}
                onChange={(checked) => setFormData({ ...formData, quoteTweetEnabled: checked })}
              />
            </div>
            {formData.quoteTweetEnabled && (
              <>
                <RadioGroup
                  options={executionModeOptions}
                  value={formData.quoteTweetMode}
                  onChange={(value) => setFormData({ ...formData, quoteTweetMode: value as ActionExecutionMode })}
                />
                <MinFiltersSection
                  filters={formData.quoteTweetMinFilters}
                  onChange={(filters) => setFormData({ ...formData, quoteTweetMinFilters: filters })}
                />
              </>
            )}
          </div>
        </div>
      </div>

      {/* Processing Limits */}
      <div className="rounded-lg border bg-card p-6 space-y-4">
        <h2 className="text-lg font-semibold">Limites de Procesamiento</h2>
        <div className="grid grid-cols-2 gap-4">
          <Slider
            label="Max posts a procesar"
            value={formData.maxPostsToProcess}
            onChange={(value) => setFormData({ ...formData, maxPostsToProcess: value })}
            min={10}
            max={500}
          />
          <Slider
            label="Max interacciones por autor"
            value={formData.maxInteractionsPerAuthor}
            onChange={(value) => setFormData({ ...formData, maxInteractionsPerAuthor: value })}
            min={1}
            max={10}
          />
          <Slider
            label="Ventana de autor (minutos)"
            value={formData.authorInteractionWindowMinutes}
            onChange={(value) => setFormData({ ...formData, authorInteractionWindowMinutes: value })}
            min={1}
            max={60}
          />
        </div>
      </div>

      {/* AI Filtering */}
      <div className="rounded-lg border bg-card p-6 space-y-4">
        <div className="flex items-center gap-2">
          <Brain className="h-5 w-5 text-purple-500" />
          <h2 className="text-lg font-semibold">Filtrado AI</h2>
        </div>
        <div className="space-y-4">
          <Switch
            checked={formData.aiFilteringEnabled}
            onChange={(checked) => setFormData({ ...formData, aiFilteringEnabled: checked })}
            label="Filtrado AI General"
          />
          {formData.aiFilteringEnabled && (
            <div className="space-y-3">
              <textarea
                value={formData.aiFilteringInstructions}
                onChange={(e) => setFormData({ ...formData, aiFilteringInstructions: e.target.value })}
                className="w-full rounded-md border bg-background px-3 py-2"
                rows={3}
                placeholder="Instrucciones para el filtro AI general..."
              />
              <Slider
                label={`Umbral: ${formData.aiFilteringThreshold}%`}
                value={formData.aiFilteringThreshold}
                onChange={(value) => setFormData({ ...formData, aiFilteringThreshold: value })}
                min={0}
                max={100}
              />
            </div>
          )}
        </div>

        {/* Test AI Filter */}
        <div className="pt-4 border-t space-y-3">
          <div className="flex items-center gap-2">
            <FlaskConical className="h-4 w-4 text-yellow-500" />
            <span className="text-sm font-medium">Probar Filtro AI</span>
          </div>
          <textarea
            value={testTweetText}
            onChange={(e) => setTestTweetText(e.target.value)}
            className="w-full rounded-md border bg-background px-3 py-2"
            rows={2}
            placeholder="Pega el texto de un tweet para probar..."
          />
          <Button type="button" onClick={handleTestAiFilter} disabled={isTestingAi || !testTweetText.trim()}>
            {isTestingAi && <Loader2 className="h-4 w-4 animate-spin mr-2" />}
            Probar
          </Button>
          {aiFilterResult && (
            <div className="rounded bg-muted p-2 text-sm">
              <strong>Resultado:</strong> {aiFilterResult}
            </div>
          )}
        </div>
      </div>

      {/* AI Reply */}
      <div className="rounded-lg border bg-card p-6 space-y-4">
        <div className="flex items-center gap-2">
          <Sparkles className="h-5 w-5 text-amber-500" />
          <h2 className="text-lg font-semibold">Reply AI</h2>
        </div>
        <Switch
          checked={formData.aiReplyEnabled}
          onChange={(checked) => setFormData({ ...formData, aiReplyEnabled: checked })}
          label="Generar replies con AI"
        />
        {formData.aiReplyEnabled && (
          <div className="space-y-3">
            <textarea
              value={formData.aiReplyInstructions}
              onChange={(e) => setFormData({ ...formData, aiReplyInstructions: e.target.value })}
              className="w-full rounded-md border bg-background px-3 py-2"
              rows={3}
              placeholder="Instrucciones para generar replies..."
            />
            {/* Test Reply */}
            <div className="pt-4 border-t space-y-3">
              <div className="flex items-center gap-2">
                <FlaskConical className="h-4 w-4 text-yellow-500" />
                <span className="text-sm font-medium">Probar Reply AI</span>
              </div>
              <textarea
                value={testReplyText}
                onChange={(e) => setTestReplyText(e.target.value)}
                className="w-full rounded-md border bg-background px-3 py-2"
                rows={2}
                placeholder="Pega el texto de un tweet para generar un reply..."
              />
              <Button type="button" onClick={handleTestAiReply} disabled={isTestingReply || !testReplyText.trim() || !formData.aiReplyInstructions.trim()}>
                {isTestingReply && <Loader2 className="h-4 w-4 animate-spin mr-2" />}
                Generar Reply
              </Button>
              {aiReplyResult && (
                <div className="rounded bg-muted p-2 text-sm">
                  <strong>Reply generado:</strong> {aiReplyResult}
                </div>
              )}
            </div>
          </div>
        )}
      </div>

      {/* Error */}
      {error && (
        <div className="rounded-md bg-red-500/10 border border-red-500 p-4 text-red-500">
          {error}
        </div>
      )}

      {/* Actions */}
      <div className="flex justify-end gap-4">
        <Button type="button" variant="outline" onClick={onCancel}>
          Cancelar
        </Button>
        <Button type="submit" disabled={loading || !formData.name.trim()}>
          {loading && <Loader2 className="h-4 w-4 animate-spin mr-2" />}
          {submitLabel}
        </Button>
      </div>
    </form>
  );
}
