import { useState } from "react";
import { Loader2, X, ThumbsUp, MessageSquare, Share2, MessageCircle, Brain, Sparkles, FlaskConical, Link, Heart, Filter } from "lucide-react";
import { Button, Switch, RadioGroup, Slider, Tabs, TabsList, TabsTrigger, TabsContent } from "@/shared/ui";
import { apiClient, ActionExecutionMode, TestAiFilteringCommand, TestAiCommentCommand } from "@/shared/api";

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
  minComments: MinFilterConfig;
}

export interface LinkedinFeedConfigFormData {
  name: string;
  description: string;
  customSearchUrl: string;
  includeKeywords: string[];
  excludeKeywords: string[];
  likeEnabled: boolean;
  likeMode: ActionExecutionMode;
  commentEnabled: boolean;
  commentMode: ActionExecutionMode;
  commentOnBestResponse: boolean;
  shareEnabled: boolean;
  shareMode: ActionExecutionMode;
  shareWithCommentEnabled: boolean;
  shareWithCommentMode: ActionExecutionMode;
  maxLikesPerSession: number;
  maxCommentsPerSession: number;
  maxSharesPerSession: number;
  maxPostsToProcess: number;
  maxInteractionsPerAuthor: number;
  authorInteractionWindowMinutes: number;
  aiFilteringEnabled: boolean;
  aiFilteringInstructions: string;
  aiFilteringThreshold: number;
  aiFilteringLikeEnabled: boolean;
  aiFilteringLikeInstructions: string;
  aiFilteringCommentEnabled: boolean;
  aiFilteringCommentInstructions: string;
  aiFilteringShareEnabled: boolean;
  aiFilteringShareInstructions: string;
  aiFilteringShareWithCommentEnabled: boolean;
  aiFilteringShareWithCommentInstructions: string;
  aiCommentEnabled: boolean;
  aiCommentInstructions: string;
  aiShareWithCommentEnabled: boolean;
  aiShareWithCommentInstructions: string;
  // New min filters per action
  likeMinFilters: ActionMinFilters;
  commentMinFilters: ActionMinFilters;
  shareMinFilters: ActionMinFilters;
  shareWithCommentMinFilters: ActionMinFilters;
}

const defaultMinFilters: ActionMinFilters = {
  minLikes: { enabled: false, minValue: 0 },
  minComments: { enabled: false, minValue: 0 },
};

export const defaultFormData: LinkedinFeedConfigFormData = {
  name: "",
  description: "",
  customSearchUrl: "",
  includeKeywords: [],
  excludeKeywords: [],
  likeEnabled: true,
  likeMode: ActionExecutionMode.RequireApproval,
  commentEnabled: false,
  commentMode: ActionExecutionMode.RequireApproval,
  commentOnBestResponse: false,
  shareEnabled: false,
  shareMode: ActionExecutionMode.RequireApproval,
  shareWithCommentEnabled: false,
  shareWithCommentMode: ActionExecutionMode.RequireApproval,
  maxLikesPerSession: 10,
  maxCommentsPerSession: 5,
  maxSharesPerSession: 3,
  maxPostsToProcess: 100,
  maxInteractionsPerAuthor: 3,
  authorInteractionWindowMinutes: 10,
  aiFilteringEnabled: false,
  aiFilteringInstructions: "",
  aiFilteringThreshold: 70,
  aiFilteringLikeEnabled: false,
  aiFilteringLikeInstructions: "",
  aiFilteringCommentEnabled: false,
  aiFilteringCommentInstructions: "",
  aiFilteringShareEnabled: false,
  aiFilteringShareInstructions: "",
  aiFilteringShareWithCommentEnabled: false,
  aiFilteringShareWithCommentInstructions: "",
  aiCommentEnabled: false,
  aiCommentInstructions: "",
  aiShareWithCommentEnabled: false,
  aiShareWithCommentInstructions: "",
  likeMinFilters: { ...defaultMinFilters },
  commentMinFilters: { ...defaultMinFilters },
  shareMinFilters: { ...defaultMinFilters },
  shareWithCommentMinFilters: { ...defaultMinFilters },
};

// MinFiltersSection component for rendering MinLikes and MinComments filters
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
        {/* MinComments Filter */}
        <div className="rounded border p-2 space-y-1">
          <div className="flex items-center gap-2">
            <MessageSquare className="h-3 w-3 text-blue-400" />
            <Switch
              checked={filters.minComments.enabled}
              onChange={(checked) => onChange({
                ...filters,
                minComments: { ...filters.minComments, enabled: checked }
              })}
              label="Min Comentarios"
            />
          </div>
          {filters.minComments.enabled && (
            <Slider
              value={filters.minComments.minValue}
              onChange={(value) => onChange({
                ...filters,
                minComments: { ...filters.minComments, minValue: value }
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

interface LinkedinFeedConfigFormProps {
  initialData?: LinkedinFeedConfigFormData;
  onSubmit: (data: LinkedinFeedConfigFormData) => Promise<void>;
  onCancel: () => void;
  submitLabel: string;
  loading: boolean;
  error: string | null;
}

export function LinkedinFeedConfigForm({
  initialData = defaultFormData,
  onSubmit,
  onCancel,
  submitLabel,
  loading,
  error,
}: LinkedinFeedConfigFormProps) {
  const [formData, setFormData] = useState<LinkedinFeedConfigFormData>(initialData);
  const [newKeyword, setNewKeyword] = useState("");
  const [newExcludeKeyword, setNewExcludeKeyword] = useState("");

  // AI Testing states
  const [testPostText, setTestPostText] = useState("");
  const [testFilteringResult, setTestFilteringResult] = useState<{
    generalScore: number | null;
    likeScore: number | null;
    commentScore: number | null;
    shareScore: number | null;
    shareWithCommentScore: number | null;
  } | null>(null);
  const [testCommentResult, setTestCommentResult] = useState<string | null>(null);
  const [testingFiltering, setTestingFiltering] = useState(false);
  const [testingComment, setTestingComment] = useState(false);
  const [activeActionTab, setActiveActionTab] = useState("like");

  const handleChange = (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>) => {
    const { name, value } = e.target;
    setFormData((prev) => ({ ...prev, [name]: value }));
  };

  const handleTestFiltering = async () => {
    const hasAnyFiltering = formData.aiFilteringInstructions.trim() ||
      formData.aiFilteringLikeInstructions.trim() ||
      formData.aiFilteringCommentInstructions.trim() ||
      formData.aiFilteringShareInstructions.trim() ||
      formData.aiFilteringShareWithCommentInstructions.trim();

    if (!testPostText.trim() || !hasAnyFiltering) return;

    setTestingFiltering(true);
    setTestFilteringResult(null);
    try {
      const command = new TestAiFilteringCommand({
        postText: testPostText,
        generalInstructions: formData.aiFilteringEnabled ? formData.aiFilteringInstructions : undefined,
        likeInstructions: formData.aiFilteringLikeEnabled ? formData.aiFilteringLikeInstructions : undefined,
        commentInstructions: formData.aiFilteringCommentEnabled ? formData.aiFilteringCommentInstructions : undefined,
        shareInstructions: formData.aiFilteringShareEnabled ? formData.aiFilteringShareInstructions : undefined,
        shareWithCommentInstructions: formData.aiFilteringShareWithCommentEnabled ? formData.aiFilteringShareWithCommentInstructions : undefined,
        threshold: formData.aiFilteringThreshold,
      });
      const result = await apiClient.testAiFiltering(command);
      setTestFilteringResult({
        generalScore: result.generalScore ?? null,
        likeScore: result.likeScore ?? null,
        commentScore: result.commentScore ?? null,
        shareScore: result.shareScore ?? null,
        shareWithCommentScore: result.shareWithCommentScore ?? null,
      });
    } catch (err) {
      console.error("Error testing AI filtering:", err);
    } finally {
      setTestingFiltering(false);
    }
  };

  const handleTestComment = async () => {
    if (!testPostText.trim() || !formData.aiCommentInstructions.trim()) return;
    setTestingComment(true);
    setTestCommentResult(null);
    try {
      const command = new TestAiCommentCommand({
        postText: testPostText,
        instructions: formData.aiCommentInstructions,
      });
      const result = await apiClient.testAiComment(command);
      setTestCommentResult(result.generatedComment ?? "");
    } catch (err) {
      console.error("Error testing AI comment:", err);
    } finally {
      setTestingComment(false);
    }
  };

  const addKeyword = (type: "include" | "exclude") => {
    const keyword = type === "include" ? newKeyword.trim() : newExcludeKeyword.trim();
    if (!keyword) return;
    const field = type === "include" ? "includeKeywords" : "excludeKeywords";
    if (!formData[field].includes(keyword)) {
      setFormData((prev) => ({ ...prev, [field]: [...prev[field], keyword] }));
    }
    if (type === "include") setNewKeyword("");
    else setNewExcludeKeyword("");
  };

  const removeKeyword = (type: "include" | "exclude", keyword: string) => {
    const field = type === "include" ? "includeKeywords" : "excludeKeywords";
    setFormData((prev) => ({ ...prev, [field]: prev[field].filter((k) => k !== keyword) }));
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    await onSubmit(formData);
  };

  const hasAnyAiFiltering = formData.aiFilteringEnabled ||
    formData.aiFilteringLikeEnabled ||
    formData.aiFilteringCommentEnabled ||
    formData.aiFilteringShareEnabled ||
    formData.aiFilteringShareWithCommentEnabled;

  return (
    <>
      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-4">
          <p className="text-destructive">{error}</p>
        </div>
      )}

      <form onSubmit={handleSubmit} className="space-y-6">
        {/* 1. General Information */}
        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Informacion General</h2>
          <div className="grid gap-4 md:grid-cols-2">
            <div className="space-y-2">
              <label htmlFor="name" className="text-sm font-medium">Nombre *</label>
              <input
                id="name"
                name="name"
                type="text"
                required
                value={formData.name}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Ej: Engagement AI Posts"
              />
            </div>
            <div className="space-y-2">
              <label htmlFor="description" className="text-sm font-medium">Descripcion</label>
              <input
                id="description"
                name="description"
                type="text"
                value={formData.description}
                onChange={handleChange}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Descripcion opcional"
              />
            </div>
          </div>
          {/* Custom URL inline */}
          <div className="mt-4 space-y-2">
            <div className="flex items-center gap-2">
              <Link className="h-4 w-4 text-muted-foreground" />
              <label htmlFor="customSearchUrl" className="text-sm font-medium">URL Personalizada (opcional)</label>
            </div>
            <input
              id="customSearchUrl"
              name="customSearchUrl"
              type="url"
              value={formData.customSearchUrl}
              onChange={handleChange}
              className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
              placeholder="https://www.linkedin.com/search/results/all/?keywords=..."
            />
          </div>
        </div>

        {/* 2. Keyword Filters */}
        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Filtros de Palabras Clave</h2>
          <div className="grid gap-6 md:grid-cols-2">
            <div className="space-y-3">
              <label className="text-sm font-medium text-green-600">Incluir</label>
              <div className="flex gap-2">
                <input
                  type="text"
                  value={newKeyword}
                  onChange={(e) => setNewKeyword(e.target.value)}
                  onKeyDown={(e) => e.key === "Enter" && (e.preventDefault(), addKeyword("include"))}
                  className="flex-1 rounded-lg border bg-background px-3 py-2 text-sm"
                  placeholder="Palabra clave..."
                />
                <Button type="button" size="sm" onClick={() => addKeyword("include")}>+</Button>
              </div>
              <div className="flex flex-wrap gap-2">
                {formData.includeKeywords.map((keyword) => (
                  <span key={keyword} className="inline-flex items-center gap-1 rounded-full bg-green-500/20 px-3 py-1 text-sm text-green-600">
                    {keyword}
                    <button type="button" onClick={() => removeKeyword("include", keyword)}><X className="h-3 w-3" /></button>
                  </span>
                ))}
              </div>
            </div>
            <div className="space-y-3">
              <label className="text-sm font-medium text-red-600">Excluir</label>
              <div className="flex gap-2">
                <input
                  type="text"
                  value={newExcludeKeyword}
                  onChange={(e) => setNewExcludeKeyword(e.target.value)}
                  onKeyDown={(e) => e.key === "Enter" && (e.preventDefault(), addKeyword("exclude"))}
                  className="flex-1 rounded-lg border bg-background px-3 py-2 text-sm"
                  placeholder="Palabra a excluir..."
                />
                <Button type="button" size="sm" onClick={() => addKeyword("exclude")}>+</Button>
              </div>
              <div className="flex flex-wrap gap-2">
                {formData.excludeKeywords.map((keyword) => (
                  <span key={keyword} className="inline-flex items-center gap-1 rounded-full bg-red-500/20 px-3 py-1 text-sm text-red-600">
                    {keyword}
                    <button type="button" onClick={() => removeKeyword("exclude", keyword)}><X className="h-3 w-3" /></button>
                  </span>
                ))}
              </div>
            </div>
          </div>
        </div>

        {/* 3. Actions with Tabs */}
        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Acciones</h2>
          <Tabs value={activeActionTab} onChange={setActiveActionTab}>
            <TabsList className="w-full flex">
              <TabsTrigger value="like" icon={<ThumbsUp className="h-4 w-4" />}>
                Like {formData.likeEnabled && <span className="ml-1 h-2 w-2 rounded-full bg-blue-500" />}
              </TabsTrigger>
              <TabsTrigger value="comment" icon={<MessageSquare className="h-4 w-4" />}>
                Comentar {formData.commentEnabled && <span className="ml-1 h-2 w-2 rounded-full bg-green-500" />}
              </TabsTrigger>
              <TabsTrigger value="share" icon={<Share2 className="h-4 w-4" />}>
                Compartir {formData.shareEnabled && <span className="ml-1 h-2 w-2 rounded-full bg-purple-500" />}
              </TabsTrigger>
              <TabsTrigger value="shareWithComment" icon={<MessageCircle className="h-4 w-4" />}>
                Compartir+ {formData.shareWithCommentEnabled && <span className="ml-1 h-2 w-2 rounded-full bg-orange-500" />}
              </TabsTrigger>
            </TabsList>

            {/* Like Tab */}
            <TabsContent value="like">
              <div className="space-y-4">
                <Switch
                  checked={formData.likeEnabled}
                  onChange={(checked) => setFormData((prev) => ({ ...prev, likeEnabled: checked }))}
                  label="Habilitar Me Gusta"
                  description="Dar like a posts que cumplan los criterios"
                />
                {formData.likeEnabled && (
                  <div className="space-y-4 pt-4 border-t">
                    <div>
                      <p className="text-sm font-medium mb-2">Modo de ejecucion</p>
                      <RadioGroup
                        options={executionModeOptions}
                        value={formData.likeMode}
                        onChange={(value) => setFormData((prev) => ({ ...prev, likeMode: value }))}
                        direction="horizontal"
                        size="sm"
                      />
                    </div>
                    <MinFiltersSection
                      filters={formData.likeMinFilters}
                      onChange={(filters) => setFormData((prev) => ({ ...prev, likeMinFilters: filters }))}
                    />
                    {/* AI Filter for Like */}
                    <div className="pt-4 border-t space-y-2">
                      <div className="flex items-center gap-2">
                        <Brain className="h-4 w-4 text-blue-500" />
                        <Switch
                          checked={formData.aiFilteringLikeEnabled}
                          onChange={(checked) => setFormData((prev) => ({ ...prev, aiFilteringLikeEnabled: checked }))}
                          label="Filtro IA para Like"
                        />
                      </div>
                      {formData.aiFilteringLikeEnabled && (
                        <textarea
                          name="aiFilteringLikeInstructions"
                          value={formData.aiFilteringLikeInstructions}
                          onChange={handleChange}
                          className="w-full rounded-lg border bg-background px-3 py-2 text-sm min-h-[80px]"
                          placeholder="Ej: Like si es propuesta laboral o contenido tecnico relevante..."
                        />
                      )}
                    </div>
                  </div>
                )}
              </div>
            </TabsContent>

            {/* Comment Tab */}
            <TabsContent value="comment">
              <div className="space-y-4">
                <Switch
                  checked={formData.commentEnabled}
                  onChange={(checked) => setFormData((prev) => ({ ...prev, commentEnabled: checked, aiCommentEnabled: checked }))}
                  label="Habilitar Comentarios"
                  description="Comentar en posts que cumplan los criterios"
                />
                {formData.commentEnabled && (
                  <div className="space-y-4 pt-4 border-t">
                    <div>
                      <p className="text-sm font-medium mb-2">Modo de ejecucion</p>
                      <RadioGroup
                        options={executionModeOptions}
                        value={formData.commentMode}
                        onChange={(value) => setFormData((prev) => ({ ...prev, commentMode: value }))}
                        direction="horizontal"
                        size="sm"
                      />
                    </div>
                    <Switch
                      checked={formData.commentOnBestResponse}
                      onChange={(checked) => setFormData((prev) => ({ ...prev, commentOnBestResponse: checked }))}
                      label="Responder al mejor comentario"
                      description="En lugar de comentar el post, responde al comentario con mas reacciones"
                    />
                    <MinFiltersSection
                      filters={formData.commentMinFilters}
                      onChange={(filters) => setFormData((prev) => ({ ...prev, commentMinFilters: filters }))}
                    />
                    {/* AI Filter for Comment */}
                    <div className="pt-4 border-t space-y-2">
                      <div className="flex items-center gap-2">
                        <Brain className="h-4 w-4 text-green-500" />
                        <Switch
                          checked={formData.aiFilteringCommentEnabled}
                          onChange={(checked) => setFormData((prev) => ({ ...prev, aiFilteringCommentEnabled: checked }))}
                          label="Filtro IA para Comentar"
                        />
                      </div>
                      {formData.aiFilteringCommentEnabled && (
                        <textarea
                          name="aiFilteringCommentInstructions"
                          value={formData.aiFilteringCommentInstructions}
                          onChange={handleChange}
                          className="w-full rounded-lg border bg-background px-3 py-2 text-sm min-h-[80px]"
                          placeholder="Ej: Comentar si puedo agregar valor tecnico a la conversacion..."
                        />
                      )}
                    </div>
                    {/* AI Comment Generation */}
                    <div className="pt-4 border-t space-y-2">
                      <div className="flex items-center gap-2">
                        <Sparkles className="h-4 w-4 text-emerald-500" />
                        <p className="text-sm font-medium">Instrucciones para generar comentarios</p>
                      </div>
                      <textarea
                        name="aiCommentInstructions"
                        value={formData.aiCommentInstructions}
                        onChange={handleChange}
                        className="w-full rounded-lg border bg-background px-3 py-2 text-sm min-h-[100px]"
                        placeholder="Ej: Genera un comentario profesional y tecnico. Menciona algo especifico del contenido. Maximo 2 oraciones."
                      />
                    </div>
                  </div>
                )}
              </div>
            </TabsContent>

            {/* Share Tab */}
            <TabsContent value="share">
              <div className="space-y-4">
                <Switch
                  checked={formData.shareEnabled}
                  onChange={(checked) => setFormData((prev) => ({ ...prev, shareEnabled: checked }))}
                  label="Habilitar Compartir"
                  description="Compartir posts sin agregar comentario"
                />
                {formData.shareEnabled && (
                  <div className="space-y-4 pt-4 border-t">
                    <div>
                      <p className="text-sm font-medium mb-2">Modo de ejecucion</p>
                      <RadioGroup
                        options={executionModeOptions}
                        value={formData.shareMode}
                        onChange={(value) => setFormData((prev) => ({ ...prev, shareMode: value }))}
                        direction="horizontal"
                        size="sm"
                      />
                    </div>
                    <MinFiltersSection
                      filters={formData.shareMinFilters}
                      onChange={(filters) => setFormData((prev) => ({ ...prev, shareMinFilters: filters }))}
                    />
                    {/* AI Filter for Share */}
                    <div className="pt-4 border-t space-y-2">
                      <div className="flex items-center gap-2">
                        <Brain className="h-4 w-4 text-purple-500" />
                        <Switch
                          checked={formData.aiFilteringShareEnabled}
                          onChange={(checked) => setFormData((prev) => ({ ...prev, aiFilteringShareEnabled: checked }))}
                          label="Filtro IA para Compartir"
                        />
                      </div>
                      {formData.aiFilteringShareEnabled && (
                        <textarea
                          name="aiFilteringShareInstructions"
                          value={formData.aiFilteringShareInstructions}
                          onChange={handleChange}
                          className="w-full rounded-lg border bg-background px-3 py-2 text-sm min-h-[80px]"
                          placeholder="Ej: Compartir si es contenido educativo de alta calidad..."
                        />
                      )}
                    </div>
                  </div>
                )}
              </div>
            </TabsContent>

            {/* Share with Comment Tab */}
            <TabsContent value="shareWithComment">
              <div className="space-y-4">
                <Switch
                  checked={formData.shareWithCommentEnabled}
                  onChange={(checked) => setFormData((prev) => ({ ...prev, shareWithCommentEnabled: checked, aiShareWithCommentEnabled: checked }))}
                  label="Habilitar Compartir con Pensamientos"
                  description="Compartir posts agregando tus pensamientos"
                />
                {formData.shareWithCommentEnabled && (
                  <div className="space-y-4 pt-4 border-t">
                    <div>
                      <p className="text-sm font-medium mb-2">Modo de ejecucion</p>
                      <RadioGroup
                        options={executionModeOptions}
                        value={formData.shareWithCommentMode}
                        onChange={(value) => setFormData((prev) => ({ ...prev, shareWithCommentMode: value }))}
                        direction="horizontal"
                        size="sm"
                      />
                    </div>
                    <MinFiltersSection
                      filters={formData.shareWithCommentMinFilters}
                      onChange={(filters) => setFormData((prev) => ({ ...prev, shareWithCommentMinFilters: filters }))}
                    />
                    {/* AI Filter for Share with Comment */}
                    <div className="pt-4 border-t space-y-2">
                      <div className="flex items-center gap-2">
                        <Brain className="h-4 w-4 text-orange-500" />
                        <Switch
                          checked={formData.aiFilteringShareWithCommentEnabled}
                          onChange={(checked) => setFormData((prev) => ({ ...prev, aiFilteringShareWithCommentEnabled: checked }))}
                          label="Filtro IA para Compartir+"
                        />
                      </div>
                      {formData.aiFilteringShareWithCommentEnabled && (
                        <textarea
                          name="aiFilteringShareWithCommentInstructions"
                          value={formData.aiFilteringShareWithCommentInstructions}
                          onChange={handleChange}
                          className="w-full rounded-lg border bg-background px-3 py-2 text-sm min-h-[80px]"
                          placeholder="Ej: Si tengo insights unicos para agregar..."
                        />
                      )}
                    </div>
                    {/* AI Share with Comment Generation */}
                    <div className="pt-4 border-t space-y-2">
                      <div className="flex items-center gap-2">
                        <Sparkles className="h-4 w-4 text-orange-500" />
                        <p className="text-sm font-medium">Instrucciones para generar pensamientos</p>
                      </div>
                      <textarea
                        name="aiShareWithCommentInstructions"
                        value={formData.aiShareWithCommentInstructions}
                        onChange={handleChange}
                        className="w-full rounded-lg border bg-background px-3 py-2 text-sm min-h-[100px]"
                        placeholder="Ej: Agrega tu perspectiva sobre el tema. Menciona por que es relevante para tu red. Maximo 3 oraciones."
                      />
                    </div>
                  </div>
                )}
              </div>
            </TabsContent>
          </Tabs>
        </div>

        {/* 4. Session Limits */}
        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Limites por Sesion</h2>
          <div className="grid gap-6 md:grid-cols-2 lg:grid-cols-4">
            <Slider value={formData.maxPostsToProcess} onChange={(value) => setFormData((prev) => ({ ...prev, maxPostsToProcess: value }))} min={10} max={750} label="Posts" />
            <Slider value={formData.maxLikesPerSession} onChange={(value) => setFormData((prev) => ({ ...prev, maxLikesPerSession: value }))} min={1} max={200} label="Likes" />
            <Slider value={formData.maxCommentsPerSession} onChange={(value) => setFormData((prev) => ({ ...prev, maxCommentsPerSession: value }))} min={1} max={50} label="Comentarios" />
            <Slider value={formData.maxSharesPerSession} onChange={(value) => setFormData((prev) => ({ ...prev, maxSharesPerSession: value }))} min={1} max={50} label="Shares" />
          </div>
          <div className="mt-4 pt-4 border-t">
            <p className="text-sm font-medium mb-3">Rate Limit por Autor</p>
            <div className="grid gap-4 md:grid-cols-2">
              <Slider
                value={formData.maxInteractionsPerAuthor}
                onChange={(value) => setFormData((prev) => ({ ...prev, maxInteractionsPerAuthor: value }))}
                min={0}
                max={10}
                label="Max Interacciones"
              />
              <Slider
                value={formData.authorInteractionWindowMinutes}
                onChange={(value) => setFormData((prev) => ({ ...prev, authorInteractionWindowMinutes: value }))}
                min={1}
                max={60}
                label="Ventana (min)"
              />
            </div>
            <p className="text-xs text-muted-foreground mt-2">
              Maximo de interacciones permitidas con el mismo autor dentro de la ventana de tiempo. 0 interacciones = deshabilitado.
            </p>
          </div>
        </div>

        {/* 5. AI Filtering - General settings */}
        <div className="rounded-xl border bg-card p-6">
          <div className="flex items-center gap-3 mb-4">
            <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-violet-500/20">
              <Brain className="h-5 w-5 text-violet-500" />
            </div>
            <div>
              <h2 className="text-lg font-semibold">Filtrado General con IA</h2>
              <p className="text-sm text-muted-foreground">Filtro que aplica a todas las acciones. Los filtros por accion estan en cada tab.</p>
            </div>
          </div>

          <div className="space-y-4">
            {/* Threshold */}
            <Slider
              value={formData.aiFilteringThreshold}
              onChange={(value) => setFormData((prev) => ({ ...prev, aiFilteringThreshold: value }))}
              min={0}
              max={100}
              label="Umbral de Relevancia (%)"
            />

            {/* General Filter */}
            <div className="rounded-lg border p-4 space-y-3">
              <Switch
                checked={formData.aiFilteringEnabled}
                onChange={(checked) => setFormData((prev) => ({ ...prev, aiFilteringEnabled: checked }))}
                label="Filtro General"
                description="Posts que no pasen son descartados completamente antes de evaluar acciones individuales"
              />
              {formData.aiFilteringEnabled && (
                <textarea
                  name="aiFilteringInstructions"
                  value={formData.aiFilteringInstructions}
                  onChange={handleChange}
                  className="w-full rounded-lg border bg-background px-3 py-2 text-sm min-h-[80px]"
                  placeholder="Ej: Solo posts relevantes para desarrolladores senior en tecnologias cloud..."
                />
              )}
            </div>
          </div>
        </div>

        {/* 6. AI Test Section */}
        <div className="rounded-xl border bg-card p-6">
          <div className="flex items-center gap-3 mb-4">
            <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-cyan-500/20">
              <FlaskConical className="h-5 w-5 text-cyan-500" />
            </div>
            <div>
              <h2 className="text-lg font-semibold">Probar AI</h2>
              <p className="text-sm text-muted-foreground">Prueba los filtros y generacion de comentarios</p>
            </div>
          </div>

          <div className="space-y-4">
            <textarea
              value={testPostText}
              onChange={(e) => setTestPostText(e.target.value)}
              className="w-full rounded-lg border bg-background px-3 py-2 text-sm min-h-[100px]"
              placeholder="Pega el texto de un post de LinkedIn para probar..."
            />

            <div className="flex gap-3">
              {hasAnyAiFiltering && (
                <Button type="button" variant="outline" disabled={testingFiltering || !testPostText} onClick={handleTestFiltering}>
                  {testingFiltering && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                  Probar Filtros
                </Button>
              )}
              {formData.commentEnabled && formData.aiCommentInstructions && (
                <Button type="button" variant="outline" disabled={testingComment || !testPostText} onClick={handleTestComment}>
                  {testingComment && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                  Generar Comentario
                </Button>
              )}
            </div>

            {/* Filter Results */}
            {testFilteringResult !== null && (
              <div className="rounded-lg bg-muted/50 border p-3">
                <p className="text-sm font-medium mb-2">Filtros (umbral: {formData.aiFilteringThreshold}%):</p>
                <div className="flex flex-wrap gap-2">
                  {testFilteringResult.generalScore !== null && (
                    <span className={`text-sm px-2 py-1 rounded ${testFilteringResult.generalScore >= formData.aiFilteringThreshold ? 'bg-green-500/20 text-green-600' : 'bg-red-500/20 text-red-600'}`}>
                      General: {testFilteringResult.generalScore}%
                    </span>
                  )}
                  {testFilteringResult.likeScore !== null && (
                    <span className={`text-sm px-2 py-1 rounded ${testFilteringResult.likeScore >= formData.aiFilteringThreshold ? 'bg-green-500/20 text-green-600' : 'bg-red-500/20 text-red-600'}`}>
                      Like: {testFilteringResult.likeScore}%
                    </span>
                  )}
                  {testFilteringResult.commentScore !== null && (
                    <span className={`text-sm px-2 py-1 rounded ${testFilteringResult.commentScore >= formData.aiFilteringThreshold ? 'bg-green-500/20 text-green-600' : 'bg-red-500/20 text-red-600'}`}>
                      Comentar: {testFilteringResult.commentScore}%
                    </span>
                  )}
                  {testFilteringResult.shareScore !== null && (
                    <span className={`text-sm px-2 py-1 rounded ${testFilteringResult.shareScore >= formData.aiFilteringThreshold ? 'bg-green-500/20 text-green-600' : 'bg-red-500/20 text-red-600'}`}>
                      Compartir: {testFilteringResult.shareScore}%
                    </span>
                  )}
                  {testFilteringResult.shareWithCommentScore !== null && (
                    <span className={`text-sm px-2 py-1 rounded ${testFilteringResult.shareWithCommentScore >= formData.aiFilteringThreshold ? 'bg-green-500/20 text-green-600' : 'bg-red-500/20 text-red-600'}`}>
                      Compartir+: {testFilteringResult.shareWithCommentScore}%
                    </span>
                  )}
                </div>
              </div>
            )}

            {/* Comment Result */}
            {testCommentResult && (
              <div className="rounded-lg bg-muted/50 border p-3">
                <p className="text-sm font-medium mb-2">Comentario generado:</p>
                <p className="text-sm whitespace-pre-wrap">{testCommentResult}</p>
              </div>
            )}
          </div>
        </div>

        {/* Submit Buttons */}
        <div className="flex justify-end gap-3">
          <Button type="button" variant="outline" onClick={onCancel}>Cancelar</Button>
          <Button type="submit" disabled={loading}>
            {loading && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
            {submitLabel}
          </Button>
        </div>
      </form>
    </>
  );
}
