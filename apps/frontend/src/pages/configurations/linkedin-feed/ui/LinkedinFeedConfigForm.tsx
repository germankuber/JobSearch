import { useState } from "react";
import { Loader2, X, ThumbsUp, MessageSquare, Share2, MessageCircle, Brain, Sparkles, FlaskConical, Link } from "lucide-react";
import { Button, Switch, RadioGroup, Slider } from "@/shared/ui";
import { apiClient, ActionExecutionMode, TestAiFilteringCommand, TestAiCommentCommand } from "@/shared/api";

const executionModeOptions = [
  {
    value: ActionExecutionMode.AutoExecute,
    label: "Automatico",
    description: "Ejecutar la accion automaticamente",
  },
  {
    value: ActionExecutionMode.RequireApproval,
    label: "Requiere aprobacion",
    description: "Guardar para aprobar manualmente",
  },
];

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
  shareEnabled: boolean;
  shareMode: ActionExecutionMode;
  shareWithCommentEnabled: boolean;
  shareWithCommentMode: ActionExecutionMode;
  maxLikesPerSession: number;
  maxCommentsPerSession: number;
  maxSharesPerSession: number;
  maxPostsToProcess: number;
  // General AI Filtering
  aiFilteringEnabled: boolean;
  aiFilteringInstructions: string;
  aiFilteringThreshold: number;
  // Per-action AI Filtering
  aiFilteringLikeEnabled: boolean;
  aiFilteringLikeInstructions: string;
  aiFilteringCommentEnabled: boolean;
  aiFilteringCommentInstructions: string;
  aiFilteringShareEnabled: boolean;
  aiFilteringShareInstructions: string;
  aiFilteringShareWithCommentEnabled: boolean;
  aiFilteringShareWithCommentInstructions: string;
  // AI Comment Generation
  aiCommentEnabled: boolean;
  aiCommentInstructions: string;
}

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
  shareEnabled: false,
  shareMode: ActionExecutionMode.RequireApproval,
  shareWithCommentEnabled: false,
  shareWithCommentMode: ActionExecutionMode.RequireApproval,
  maxLikesPerSession: 10,
  maxCommentsPerSession: 5,
  maxSharesPerSession: 3,
  maxPostsToProcess: 100,
  // General AI Filtering
  aiFilteringEnabled: false,
  aiFilteringInstructions: "",
  aiFilteringThreshold: 70,
  // Per-action AI Filtering
  aiFilteringLikeEnabled: false,
  aiFilteringLikeInstructions: "",
  aiFilteringCommentEnabled: false,
  aiFilteringCommentInstructions: "",
  aiFilteringShareEnabled: false,
  aiFilteringShareInstructions: "",
  aiFilteringShareWithCommentEnabled: false,
  aiFilteringShareWithCommentInstructions: "",
  // AI Comment Generation
  aiCommentEnabled: false,
  aiCommentInstructions: "",
};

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

  const handleChange = (
    e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>
  ) => {
    const { name, value } = e.target;
    setFormData((prev) => ({
      ...prev,
      [name]: value,
    }));
  };

  const handleTestFiltering = async () => {
    // Check if any filtering is configured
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
      setFormData((prev) => ({
        ...prev,
        [field]: [...prev[field], keyword],
      }));
    }

    if (type === "include") {
      setNewKeyword("");
    } else {
      setNewExcludeKeyword("");
    }
  };

  const removeKeyword = (type: "include" | "exclude", keyword: string) => {
    const field = type === "include" ? "includeKeywords" : "excludeKeywords";
    setFormData((prev) => ({
      ...prev,
      [field]: prev[field].filter((k) => k !== keyword),
    }));
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    await onSubmit(formData);
  };

  return (
    <>
      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-4">
          <p className="text-destructive">{error}</p>
        </div>
      )}

      <form onSubmit={handleSubmit} className="space-y-6">
        {/* General Information */}
        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Informacion General</h2>
          <div className="grid gap-4 md:grid-cols-2">
            <div className="space-y-2">
              <label htmlFor="name" className="text-sm font-medium">
                Nombre de la Configuracion *
              </label>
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
              <label htmlFor="description" className="text-sm font-medium">
                Descripcion
              </label>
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
        </div>

        {/* Custom Search URL */}
        <div className="rounded-xl border bg-card p-6">
          <div className="flex items-center gap-3 mb-4">
            <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-cyan-500/20">
              <Link className="h-5 w-5 text-cyan-500" />
            </div>
            <div>
              <h2 className="text-lg font-semibold">URL de Busqueda Personalizada</h2>
              <p className="text-sm text-muted-foreground">
                Opcional: navegar a una busqueda de LinkedIn en lugar del feed principal
              </p>
            </div>
          </div>
          <div className="space-y-2">
            <label htmlFor="customSearchUrl" className="text-sm font-medium">
              URL de LinkedIn (opcional)
            </label>
            <input
              id="customSearchUrl"
              name="customSearchUrl"
              type="url"
              value={formData.customSearchUrl}
              onChange={handleChange}
              className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
              placeholder="Ej: https://www.linkedin.com/search/results/all/?keywords=blockchain%20hiring"
            />
            <p className="text-xs text-muted-foreground">
              Si dejas vacio, se navegara al feed principal de LinkedIn. La URL debe contener "linkedin".
            </p>
            {formData.customSearchUrl && !formData.customSearchUrl.toLowerCase().includes("linkedin") && (
              <p className="text-xs text-red-500">
                La URL debe ser de LinkedIn (debe contener "linkedin")
              </p>
            )}
          </div>
        </div>

        {/* Keyword Filters */}
        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Filtros de Palabras Clave</h2>
          <div className="grid gap-6 md:grid-cols-2">
            <div className="space-y-3">
              <label className="text-sm font-medium text-green-600">
                Palabras Clave Inclusivas
              </label>
              <p className="text-xs text-muted-foreground">
                Se ejecutaran acciones en posts que contengan estas palabras
              </p>
              <div className="flex gap-2">
                <input
                  type="text"
                  value={newKeyword}
                  onChange={(e) => setNewKeyword(e.target.value)}
                  onKeyDown={(e) => e.key === "Enter" && (e.preventDefault(), addKeyword("include"))}
                  className="flex-1 rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                  placeholder="Agregar palabra clave..."
                />
                <Button type="button" size="sm" onClick={() => addKeyword("include")}>
                  Agregar
                </Button>
              </div>
              <div className="flex flex-wrap gap-2">
                {formData.includeKeywords.map((keyword) => (
                  <span
                    key={keyword}
                    className="inline-flex items-center gap-1 rounded-full bg-green-500/20 px-3 py-1 text-sm text-green-600"
                  >
                    {keyword}
                    <button
                      type="button"
                      onClick={() => removeKeyword("include", keyword)}
                      className="hover:text-green-800"
                    >
                      <X className="h-3 w-3" />
                    </button>
                  </span>
                ))}
              </div>
            </div>

            <div className="space-y-3">
              <label className="text-sm font-medium text-red-600">
                Palabras Clave Exclusivas
              </label>
              <p className="text-xs text-muted-foreground">
                Se ignoraran posts que contengan estas palabras
              </p>
              <div className="flex gap-2">
                <input
                  type="text"
                  value={newExcludeKeyword}
                  onChange={(e) => setNewExcludeKeyword(e.target.value)}
                  onKeyDown={(e) => e.key === "Enter" && (e.preventDefault(), addKeyword("exclude"))}
                  className="flex-1 rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                  placeholder="Agregar palabra a excluir..."
                />
                <Button type="button" size="sm" onClick={() => addKeyword("exclude")}>
                  Agregar
                </Button>
              </div>
              <div className="flex flex-wrap gap-2">
                {formData.excludeKeywords.map((keyword) => (
                  <span
                    key={keyword}
                    className="inline-flex items-center gap-1 rounded-full bg-red-500/20 px-3 py-1 text-sm text-red-600"
                  >
                    {keyword}
                    <button
                      type="button"
                      onClick={() => removeKeyword("exclude", keyword)}
                      className="hover:text-red-800"
                    >
                      <X className="h-3 w-3" />
                    </button>
                  </span>
                ))}
              </div>
            </div>
          </div>
        </div>

        {/* Actions */}
        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Acciones</h2>
          <div className="space-y-6">
            {/* Like Action */}
            <div className="rounded-lg border p-4">
              <div className="flex items-start gap-4">
                <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-blue-500/20">
                  <ThumbsUp className="h-5 w-5 text-blue-500" />
                </div>
                <div className="flex-1 space-y-4">
                  <Switch
                    checked={formData.likeEnabled}
                    onChange={(checked) => setFormData((prev) => ({ ...prev, likeEnabled: checked }))}
                    label="Me Gusta"
                    description="Dar like a los posts que coincidan con los filtros"
                  />
                  {formData.likeEnabled && (
                    <>
                      <RadioGroup
                        options={executionModeOptions}
                        value={formData.likeMode}
                        onChange={(value) => setFormData((prev) => ({ ...prev, likeMode: value }))}
                        direction="horizontal"
                        size="sm"
                      />
                      {/* Per-action AI Filtering */}
                      <div className="border-t pt-4 mt-4">
                        <div className="flex items-center gap-2 mb-3">
                          <Brain className="h-4 w-4 text-blue-500" />
                          <span className="text-sm font-medium">Filtrado AI Especifico</span>
                        </div>
                        <Switch
                          checked={formData.aiFilteringLikeEnabled}
                          onChange={(checked) => setFormData((prev) => ({ ...prev, aiFilteringLikeEnabled: checked }))}
                          label="Habilitar filtrado AI para Me Gusta"
                          description="Evalua si el post merece un like"
                        />
                        {formData.aiFilteringLikeEnabled && (
                          <div className="space-y-2 mt-3 pl-4 border-l-2 border-blue-500/30">
                            <label className="text-sm font-medium">Instrucciones para Like</label>
                            <textarea
                              name="aiFilteringLikeInstructions"
                              value={formData.aiFilteringLikeInstructions}
                              onChange={handleChange}
                              className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring min-h-[60px]"
                              placeholder="Ej: Dar like si el autor es influyente o el contenido aporta valor unico."
                            />
                          </div>
                        )}
                      </div>
                    </>
                  )}
                </div>
              </div>
            </div>

            {/* Comment Action */}
            <div className="rounded-lg border p-4">
              <div className="flex items-start gap-4">
                <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-green-500/20">
                  <MessageSquare className="h-5 w-5 text-green-500" />
                </div>
                <div className="flex-1 space-y-4">
                  <Switch
                    checked={formData.commentEnabled}
                    onChange={(checked) => setFormData((prev) => ({ ...prev, commentEnabled: checked, aiCommentEnabled: checked }))}
                    label="Comentar"
                    description="Agregar comentarios a los posts"
                  />
                  {formData.commentEnabled && (
                    <>
                      <RadioGroup
                        options={executionModeOptions}
                        value={formData.commentMode}
                        onChange={(value) => setFormData((prev) => ({ ...prev, commentMode: value }))}
                        direction="horizontal"
                        size="sm"
                      />
                      {/* Per-action AI Filtering */}
                      <div className="border-t pt-4 mt-4">
                        <div className="flex items-center gap-2 mb-3">
                          <Brain className="h-4 w-4 text-green-500" />
                          <span className="text-sm font-medium">Filtrado AI Especifico</span>
                        </div>
                        <Switch
                          checked={formData.aiFilteringCommentEnabled}
                          onChange={(checked) => setFormData((prev) => ({ ...prev, aiFilteringCommentEnabled: checked }))}
                          label="Habilitar filtrado AI para Comentar"
                          description="Evalua si el post merece un comentario"
                        />
                        {formData.aiFilteringCommentEnabled && (
                          <div className="space-y-2 mt-3 pl-4 border-l-2 border-green-500/30">
                            <label className="text-sm font-medium">Instrucciones para Comentar</label>
                            <textarea
                              name="aiFilteringCommentInstructions"
                              value={formData.aiFilteringCommentInstructions}
                              onChange={handleChange}
                              className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring min-h-[60px]"
                              placeholder="Ej: Comentar si puedo agregar valor tecnico a la conversacion."
                            />
                          </div>
                        )}
                      </div>
                      {/* AI Comment Generation - Required when commenting is enabled */}
                      <div className="border-t pt-4 mt-4">
                        <div className="flex items-center gap-2 mb-3">
                          <Sparkles className="h-4 w-4 text-emerald-500" />
                          <span className="text-sm font-medium">Generacion de Comentarios con IA</span>
                        </div>
                        <div className="space-y-3 pl-4 border-l-2 border-emerald-500/30">
                          <div className="space-y-2">
                            <label className="text-sm font-medium">Instrucciones para generar comentarios *</label>
                            <textarea
                              name="aiCommentInstructions"
                              value={formData.aiCommentInstructions}
                              onChange={handleChange}
                              className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring min-h-[80px]"
                              placeholder="Ej: Genera un comentario profesional y tecnico. Menciona algo especifico del contenido. Maximo 2 oraciones."
                              required
                            />
                            <p className="text-xs text-muted-foreground">
                              Define como debe ser el tono y estilo de los comentarios generados
                            </p>
                          </div>
                          {/* Test AI Comment */}
                          <div className="rounded-lg border border-emerald-500/30 bg-emerald-500/5 p-3 space-y-2">
                            <div className="flex items-center gap-2">
                              <FlaskConical className="h-3 w-3 text-emerald-500" />
                              <span className="text-xs font-medium">Probar generacion</span>
                            </div>
                            <textarea
                              value={testPostText}
                              onChange={(e) => setTestPostText(e.target.value)}
                              className="w-full rounded-lg border bg-background px-2 py-1 text-xs focus:outline-none focus:ring-2 focus:ring-ring min-h-[50px]"
                              placeholder="Pega texto de un post para probar..."
                            />
                            <Button
                              type="button"
                              size="sm"
                              variant="outline"
                              disabled={testingComment || !testPostText || !formData.aiCommentInstructions}
                              onClick={handleTestComment}
                            >
                              {testingComment && <Loader2 className="mr-2 h-3 w-3 animate-spin" />}
                              Generar Comentario
                            </Button>
                            {testCommentResult && (
                              <div className="rounded-lg bg-background border p-2">
                                <p className="text-xs text-muted-foreground mb-1">Comentario generado:</p>
                                <p className="text-xs whitespace-pre-wrap">{testCommentResult}</p>
                              </div>
                            )}
                          </div>
                        </div>
                      </div>
                    </>
                  )}
                </div>
              </div>
            </div>

            {/* Share Action */}
            <div className="rounded-lg border p-4">
              <div className="flex items-start gap-4">
                <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-purple-500/20">
                  <Share2 className="h-5 w-5 text-purple-500" />
                </div>
                <div className="flex-1 space-y-4">
                  <Switch
                    checked={formData.shareEnabled}
                    onChange={(checked) => setFormData((prev) => ({ ...prev, shareEnabled: checked }))}
                    label="Compartir"
                    description="Compartir los posts en tu perfil"
                  />
                  {formData.shareEnabled && (
                    <>
                      <RadioGroup
                        options={executionModeOptions}
                        value={formData.shareMode}
                        onChange={(value) => setFormData((prev) => ({ ...prev, shareMode: value }))}
                        direction="horizontal"
                        size="sm"
                      />
                      {/* Per-action AI Filtering */}
                      <div className="border-t pt-4 mt-4">
                        <div className="flex items-center gap-2 mb-3">
                          <Brain className="h-4 w-4 text-purple-500" />
                          <span className="text-sm font-medium">Filtrado AI Especifico</span>
                        </div>
                        <Switch
                          checked={formData.aiFilteringShareEnabled}
                          onChange={(checked) => setFormData((prev) => ({ ...prev, aiFilteringShareEnabled: checked }))}
                          label="Habilitar filtrado AI para Compartir"
                          description="Evalua si el post merece ser compartido"
                        />
                        {formData.aiFilteringShareEnabled && (
                          <div className="space-y-2 mt-3 pl-4 border-l-2 border-purple-500/30">
                            <label className="text-sm font-medium">Instrucciones para Compartir</label>
                            <textarea
                              name="aiFilteringShareInstructions"
                              value={formData.aiFilteringShareInstructions}
                              onChange={handleChange}
                              className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring min-h-[60px]"
                              placeholder="Ej: Compartir si es altamente relevante para mi red profesional."
                            />
                          </div>
                        )}
                      </div>
                    </>
                  )}
                </div>
              </div>
            </div>

            {/* Share with Comment Action */}
            <div className="rounded-lg border p-4">
              <div className="flex items-start gap-4">
                <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-orange-500/20">
                  <MessageCircle className="h-5 w-5 text-orange-500" />
                </div>
                <div className="flex-1 space-y-4">
                  <Switch
                    checked={formData.shareWithCommentEnabled}
                    onChange={(checked) => setFormData((prev) => ({ ...prev, shareWithCommentEnabled: checked }))}
                    label="Compartir con Comentario"
                    description="Compartir los posts agregando tu propio comentario"
                  />
                  {formData.shareWithCommentEnabled && (
                    <>
                      <RadioGroup
                        options={executionModeOptions}
                        value={formData.shareWithCommentMode}
                        onChange={(value) => setFormData((prev) => ({ ...prev, shareWithCommentMode: value }))}
                        direction="horizontal"
                        size="sm"
                      />
                      {/* Per-action AI Filtering */}
                      <div className="border-t pt-4 mt-4">
                        <div className="flex items-center gap-2 mb-3">
                          <Brain className="h-4 w-4 text-orange-500" />
                          <span className="text-sm font-medium">Filtrado AI Especifico</span>
                        </div>
                        <Switch
                          checked={formData.aiFilteringShareWithCommentEnabled}
                          onChange={(checked) => setFormData((prev) => ({ ...prev, aiFilteringShareWithCommentEnabled: checked }))}
                          label="Habilitar filtrado AI para Compartir con Comentario"
                          description="Evalua si el post merece compartirse con comentario"
                        />
                        {formData.aiFilteringShareWithCommentEnabled && (
                          <div className="space-y-2 mt-3 pl-4 border-l-2 border-orange-500/30">
                            <label className="text-sm font-medium">Instrucciones para Compartir con Comentario</label>
                            <textarea
                              name="aiFilteringShareWithCommentInstructions"
                              value={formData.aiFilteringShareWithCommentInstructions}
                              onChange={handleChange}
                              className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring min-h-[60px]"
                              placeholder="Ej: Compartir con comentario si tengo insights unicos para agregar."
                            />
                          </div>
                        )}
                      </div>
                    </>
                  )}
                </div>
              </div>
            </div>
          </div>
        </div>

        {/* Session Limits */}
        <div className="rounded-xl border bg-card p-6">
          <h2 className="mb-4 text-lg font-semibold">Limites por Sesion</h2>
          <div className="grid gap-8 md:grid-cols-2">
            <Slider
              value={formData.maxPostsToProcess}
              onChange={(value) => setFormData((prev) => ({ ...prev, maxPostsToProcess: value }))}
              min={10}
              max={500}
              label="Max Posts a Procesar"
            />
            <Slider
              value={formData.maxLikesPerSession}
              onChange={(value) => setFormData((prev) => ({ ...prev, maxLikesPerSession: value }))}
              min={1}
              max={50}
              label="Max Likes"
            />
            <Slider
              value={formData.maxCommentsPerSession}
              onChange={(value) => setFormData((prev) => ({ ...prev, maxCommentsPerSession: value }))}
              min={1}
              max={20}
              label="Max Comentarios"
            />
            <Slider
              value={formData.maxSharesPerSession}
              onChange={(value) => setFormData((prev) => ({ ...prev, maxSharesPerSession: value }))}
              min={1}
              max={10}
              label="Max Shares"
            />
          </div>
        </div>

        {/* AI Filtering Section - General */}
        <div className="rounded-xl border bg-card p-6">
          <div className="flex items-center gap-3 mb-4">
            <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-violet-500/20">
              <Brain className="h-5 w-5 text-violet-500" />
            </div>
            <div>
              <h2 className="text-lg font-semibold">Filtrado General con IA</h2>
              <p className="text-sm text-muted-foreground">
                Filtro general que aplica a todas las acciones. Los posts que no pasen son descartados completamente.
              </p>
            </div>
          </div>
          <div className="space-y-4">
            <Switch
              checked={formData.aiFilteringEnabled}
              onChange={(checked) => setFormData((prev) => ({ ...prev, aiFilteringEnabled: checked }))}
              label="Habilitar Filtrado General"
              description="Evalua cada post con IA antes de ejecutar cualquier accion"
            />
            {formData.aiFilteringEnabled && (
              <div className="space-y-2 pl-4 border-l-2 border-violet-500/30">
                <label className="text-sm font-medium">Instrucciones Generales</label>
                <textarea
                  name="aiFilteringInstructions"
                  value={formData.aiFilteringInstructions}
                  onChange={handleChange}
                  rows={3}
                  className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                  placeholder="Ej: Evalua si el post es relevante para un desarrollador de software senior interesado en arquitectura de sistemas..."
                />
              </div>
            )}
            <Slider
              value={formData.aiFilteringThreshold}
              onChange={(value) => setFormData((prev) => ({ ...prev, aiFilteringThreshold: value }))}
              min={0}
              max={100}
              label="Umbral de Relevancia (%) - Aplica a todos los filtros"
            />
            <p className="text-xs text-muted-foreground">
              Las acciones solo se ejecutaran si el score es mayor o igual a {formData.aiFilteringThreshold}%
            </p>
          </div>
        </div>

        {/* AI Test Section */}
        <div className="rounded-xl border bg-card p-6">
          <div className="flex items-center gap-3 mb-4">
            <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-cyan-500/20">
              <FlaskConical className="h-5 w-5 text-cyan-500" />
            </div>
            <div>
              <h2 className="text-lg font-semibold">Probar Filtros AI</h2>
              <p className="text-sm text-muted-foreground">
                Prueba todos los filtros habilitados con un texto de ejemplo
              </p>
            </div>
          </div>
          <div className="space-y-4">
            <div className="space-y-2">
              <label className="text-sm font-medium">Texto del Post</label>
              <textarea
                value={testPostText}
                onChange={(e) => setTestPostText(e.target.value)}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring min-h-[100px]"
                placeholder="Pega el texto de un post de LinkedIn para probar los filtros..."
              />
            </div>
            <div className="flex items-start gap-4">
              <Button
                type="button"
                variant="outline"
                disabled={testingFiltering || !testPostText}
                onClick={handleTestFiltering}
              >
                {testingFiltering && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                Probar Filtros
              </Button>
              {testFilteringResult !== null && (
                <div className="flex-1 rounded-lg bg-muted/50 border p-3 space-y-2">
                  <p className="text-sm font-medium">Resultados (umbral: {formData.aiFilteringThreshold}%):</p>
                  <div className="grid grid-cols-2 gap-2">
                    {testFilteringResult.generalScore !== null && (
                      <div className={`text-sm px-2 py-1 rounded ${testFilteringResult.generalScore >= formData.aiFilteringThreshold ? 'bg-green-500/20 text-green-600' : 'bg-red-500/20 text-red-600'}`}>
                        General: {testFilteringResult.generalScore}%
                      </div>
                    )}
                    {testFilteringResult.likeScore !== null && (
                      <div className={`text-sm px-2 py-1 rounded ${testFilteringResult.likeScore >= formData.aiFilteringThreshold ? 'bg-green-500/20 text-green-600' : 'bg-red-500/20 text-red-600'}`}>
                        Me Gusta: {testFilteringResult.likeScore}%
                      </div>
                    )}
                    {testFilteringResult.commentScore !== null && (
                      <div className={`text-sm px-2 py-1 rounded ${testFilteringResult.commentScore >= formData.aiFilteringThreshold ? 'bg-green-500/20 text-green-600' : 'bg-red-500/20 text-red-600'}`}>
                        Comentar: {testFilteringResult.commentScore}%
                      </div>
                    )}
                    {testFilteringResult.shareScore !== null && (
                      <div className={`text-sm px-2 py-1 rounded ${testFilteringResult.shareScore >= formData.aiFilteringThreshold ? 'bg-green-500/20 text-green-600' : 'bg-red-500/20 text-red-600'}`}>
                        Compartir: {testFilteringResult.shareScore}%
                      </div>
                    )}
                    {testFilteringResult.shareWithCommentScore !== null && (
                      <div className={`text-sm px-2 py-1 rounded ${testFilteringResult.shareWithCommentScore >= formData.aiFilteringThreshold ? 'bg-green-500/20 text-green-600' : 'bg-red-500/20 text-red-600'}`}>
                        Compartir+Comentario: {testFilteringResult.shareWithCommentScore}%
                      </div>
                    )}
                  </div>
                  {testFilteringResult.generalScore === null && testFilteringResult.likeScore === null && testFilteringResult.commentScore === null && testFilteringResult.shareScore === null && testFilteringResult.shareWithCommentScore === null && (
                    <p className="text-sm text-muted-foreground">No hay filtros AI habilitados para probar</p>
                  )}
                </div>
              )}
            </div>
          </div>
        </div>

        {/* Submit Buttons */}
        <div className="flex justify-end gap-3">
          <Button
            type="button"
            variant="outline"
            onClick={onCancel}
          >
            Cancelar
          </Button>
          <Button type="submit" disabled={loading}>
            {loading && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
            {submitLabel}
          </Button>
        </div>
      </form>
    </>
  );
}
