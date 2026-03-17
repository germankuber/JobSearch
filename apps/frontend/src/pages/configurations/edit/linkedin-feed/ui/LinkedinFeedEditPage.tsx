import { useState, useEffect } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, Loader2, Rss, X, ThumbsUp, MessageSquare, Share2, MessageCircle, Brain, Sparkles, FlaskConical } from "lucide-react";
import { Button, Switch, RadioGroup, Slider } from "@/shared/ui";
import { apiClient, UpdateLinkedInFeedConfigurationCommand, ActionExecutionMode, TestAiFilteringCommand, TestAiCommentCommand } from "@/shared/api";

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

export function LinkedinFeedEditPage() {
  const navigate = useNavigate();
  const { configurationId } = useParams<{ configurationId: string }>();
  const [loading, setLoading] = useState(false);
  const [loadingData, setLoadingData] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [newKeyword, setNewKeyword] = useState("");
  const [newExcludeKeyword, setNewExcludeKeyword] = useState("");

  const [formData, setFormData] = useState({
    name: "",
    description: "",
    includeKeywords: [] as string[],
    excludeKeywords: [] as string[],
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
    aiFilteringEnabled: false,
    aiFilteringInstructions: "",
    aiFilteringThreshold: 70,
    aiCommentEnabled: false,
    aiCommentInstructions: "",
  });

  // AI Testing states
  const [testPostText, setTestPostText] = useState("");
  const [testFilteringResult, setTestFilteringResult] = useState<number | null>(null);
  const [testCommentResult, setTestCommentResult] = useState<string | null>(null);
  const [testingFiltering, setTestingFiltering] = useState(false);
  const [testingComment, setTestingComment] = useState(false);

  useEffect(() => {
    const loadConfiguration = async () => {
      if (!configurationId) return;

      try {
        const response = await apiClient.getLinkedInFeedConfiguration(configurationId);
        setFormData({
          name: response.name ?? "",
          description: response.description ?? "",
          includeKeywords: response.includeKeywords ?? [],
          excludeKeywords: response.excludeKeywords ?? [],
          likeEnabled: response.likeEnabled ?? true,
          likeMode: response.likeMode ?? ActionExecutionMode.RequireApproval,
          commentEnabled: response.commentEnabled ?? false,
          commentMode: response.commentMode ?? ActionExecutionMode.RequireApproval,
          shareEnabled: response.shareEnabled ?? false,
          shareMode: response.shareMode ?? ActionExecutionMode.RequireApproval,
          shareWithCommentEnabled: response.shareWithCommentEnabled ?? false,
          shareWithCommentMode: response.shareWithCommentMode ?? ActionExecutionMode.RequireApproval,
          maxLikesPerSession: response.maxLikesPerSession ?? 10,
          maxCommentsPerSession: response.maxCommentsPerSession ?? 5,
          maxSharesPerSession: response.maxSharesPerSession ?? 3,
          maxPostsToProcess: response.maxPostsToProcess ?? 100,
          aiFilteringEnabled: response.aiFilteringEnabled ?? false,
          aiFilteringInstructions: response.aiFilteringInstructions ?? "",
          aiFilteringThreshold: response.aiFilteringThreshold ?? 70,
          aiCommentEnabled: response.aiCommentEnabled ?? false,
          aiCommentInstructions: response.aiCommentInstructions ?? "",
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

  const handleChange = (
    e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement>
  ) => {
    const { name, value } = e.target;
    setFormData((prev) => ({
      ...prev,
      [name]: value,
    }));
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
    if (!configurationId) return;

    setLoading(true);
    setError(null);

    try {
      const command = new UpdateLinkedInFeedConfigurationCommand({
        id: configurationId,
        name: formData.name,
        description: formData.description || undefined,
        includeKeywords: formData.includeKeywords,
        excludeKeywords: formData.excludeKeywords,
        likeEnabled: formData.likeEnabled,
        likeMode: formData.likeMode,
        commentEnabled: formData.commentEnabled,
        commentMode: formData.commentMode,
        shareEnabled: formData.shareEnabled,
        shareMode: formData.shareMode,
        shareWithCommentEnabled: formData.shareWithCommentEnabled,
        shareWithCommentMode: formData.shareWithCommentMode,
        maxLikesPerSession: formData.maxLikesPerSession,
        maxCommentsPerSession: formData.maxCommentsPerSession,
        maxSharesPerSession: formData.maxSharesPerSession,
        maxPostsToProcess: formData.maxPostsToProcess,
        aiFilteringEnabled: formData.aiFilteringEnabled,
        aiFilteringInstructions: formData.aiFilteringInstructions || undefined,
        aiFilteringThreshold: formData.aiFilteringThreshold,
        aiCommentEnabled: formData.aiCommentEnabled,
        aiCommentInstructions: formData.aiCommentInstructions || undefined,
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

      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-4">
          <p className="text-destructive">{error}</p>
        </div>
      )}

      <form onSubmit={handleSubmit} className="space-y-6">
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
                    <RadioGroup
                      options={executionModeOptions}
                      value={formData.likeMode}
                      onChange={(value) => setFormData((prev) => ({ ...prev, likeMode: value }))}
                      direction="horizontal"
                      size="sm"
                    />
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
                    onChange={(checked) => setFormData((prev) => ({ ...prev, commentEnabled: checked }))}
                    label="Comentar"
                    description="Agregar comentarios a los posts"
                  />
                  {formData.commentEnabled && (
                    <RadioGroup
                      options={executionModeOptions}
                      value={formData.commentMode}
                      onChange={(value) => setFormData((prev) => ({ ...prev, commentMode: value }))}
                      direction="horizontal"
                      size="sm"
                    />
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
                    <RadioGroup
                      options={executionModeOptions}
                      value={formData.shareMode}
                      onChange={(value) => setFormData((prev) => ({ ...prev, shareMode: value }))}
                      direction="horizontal"
                      size="sm"
                    />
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
                    <RadioGroup
                      options={executionModeOptions}
                      value={formData.shareWithCommentMode}
                      onChange={(value) => setFormData((prev) => ({ ...prev, shareWithCommentMode: value }))}
                      direction="horizontal"
                      size="sm"
                    />
                  )}
                </div>
              </div>
            </div>
          </div>
        </div>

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

        {/* AI Filtering Section */}
        <div className="rounded-xl border bg-card p-6">
          <div className="flex items-center gap-3 mb-4">
            <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-violet-500/20">
              <Brain className="h-5 w-5 text-violet-500" />
            </div>
            <div>
              <h2 className="text-lg font-semibold">Filtrado con IA</h2>
              <p className="text-sm text-muted-foreground">
                Usa IA para evaluar la relevancia de los posts mas alla de las palabras clave
              </p>
            </div>
          </div>

          <div className="space-y-4">
            <Switch
              checked={formData.aiFilteringEnabled}
              onChange={(checked) => setFormData((prev) => ({ ...prev, aiFilteringEnabled: checked }))}
              label="Habilitar Filtrado con IA"
              description="Evalua cada post con IA antes de ejecutar acciones"
            />

            {formData.aiFilteringEnabled && (
              <div className="space-y-4 pl-4 border-l-2 border-violet-500/30">
                <div className="space-y-2">
                  <label className="text-sm font-medium">Instrucciones de Filtrado</label>
                  <textarea
                    value={formData.aiFilteringInstructions}
                    onChange={(e) => setFormData((prev) => ({ ...prev, aiFilteringInstructions: e.target.value }))}
                    className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring min-h-[100px]"
                    placeholder="Ej: Evalua si este post habla genuinamente sobre desarrollo blockchain, smart contracts o DeFi. Ignora posts de marketing o spam."
                  />
                </div>

                <Slider
                  value={formData.aiFilteringThreshold}
                  onChange={(value) => setFormData((prev) => ({ ...prev, aiFilteringThreshold: value }))}
                  min={0}
                  max={100}
                  label={`Umbral de Relevancia: ${formData.aiFilteringThreshold}%`}
                />
                <p className="text-xs text-muted-foreground">
                  Solo se procesaran posts con un porcentaje de relevancia mayor o igual a este umbral
                </p>

                {/* Test AI Filtering */}
                <div className="rounded-lg border border-violet-500/30 bg-violet-500/5 p-4 space-y-3">
                  <div className="flex items-center gap-2">
                    <FlaskConical className="h-4 w-4 text-violet-500" />
                    <span className="text-sm font-medium">Probar Filtrado</span>
                  </div>
                  <textarea
                    value={testPostText}
                    onChange={(e) => setTestPostText(e.target.value)}
                    className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring min-h-[80px]"
                    placeholder="Pega aqui el texto de un post de LinkedIn para probar..."
                  />
                  <div className="flex items-center gap-3">
                    <Button
                      type="button"
                      size="sm"
                      variant="outline"
                      disabled={testingFiltering || !testPostText || !formData.aiFilteringInstructions}
                      onClick={async () => {
                        setTestingFiltering(true);
                        setTestFilteringResult(null);
                        try {
                          const result = await apiClient.testAiFiltering(
                            new TestAiFilteringCommand({
                              postText: testPostText,
                              instructions: formData.aiFilteringInstructions,
                            })
                          );
                          setTestFilteringResult(result.relevancePercentage ?? 0);
                        } catch (err) {
                          console.error(err);
                        } finally {
                          setTestingFiltering(false);
                        }
                      }}
                    >
                      {testingFiltering && <Loader2 className="mr-2 h-3 w-3 animate-spin" />}
                      Probar Filtrado
                    </Button>
                    {testFilteringResult !== null && (
                      <div className={`text-sm font-medium ${testFilteringResult >= formData.aiFilteringThreshold ? 'text-green-500' : 'text-red-500'}`}>
                        Relevancia: {testFilteringResult}% {testFilteringResult >= formData.aiFilteringThreshold ? '✓ Pasaria' : '✗ No pasaria'}
                      </div>
                    )}
                  </div>
                </div>
              </div>
            )}
          </div>
        </div>

        {/* AI Comment Generation Section */}
        <div className="rounded-xl border bg-card p-6">
          <div className="flex items-center gap-3 mb-4">
            <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-emerald-500/20">
              <Sparkles className="h-5 w-5 text-emerald-500" />
            </div>
            <div>
              <h2 className="text-lg font-semibold">Comentarios con IA</h2>
              <p className="text-sm text-muted-foreground">
                Genera comentarios personalizados automaticamente usando IA
              </p>
            </div>
          </div>

          <div className="space-y-4">
            <Switch
              checked={formData.aiCommentEnabled}
              onChange={(checked) => setFormData((prev) => ({ ...prev, aiCommentEnabled: checked }))}
              label="Habilitar Comentarios con IA"
              description="Genera comentarios personalizados para cada post"
            />

            {formData.aiCommentEnabled && (
              <div className="space-y-4 pl-4 border-l-2 border-emerald-500/30">
                <div className="space-y-2">
                  <label className="text-sm font-medium">Instrucciones para Comentarios</label>
                  <textarea
                    value={formData.aiCommentInstructions}
                    onChange={(e) => setFormData((prev) => ({ ...prev, aiCommentInstructions: e.target.value }))}
                    className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring min-h-[100px]"
                    placeholder="Ej: Genera un comentario profesional y tecnico. Menciona algo especifico del contenido. Maximo 2 oraciones."
                  />
                </div>

                {/* Test AI Comment */}
                <div className="rounded-lg border border-emerald-500/30 bg-emerald-500/5 p-4 space-y-3">
                  <div className="flex items-center gap-2">
                    <FlaskConical className="h-4 w-4 text-emerald-500" />
                    <span className="text-sm font-medium">Probar Generacion de Comentario</span>
                  </div>
                  <textarea
                    value={testPostText}
                    onChange={(e) => setTestPostText(e.target.value)}
                    className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring min-h-[80px]"
                    placeholder="Pega aqui el texto de un post de LinkedIn para probar..."
                  />
                  <Button
                    type="button"
                    size="sm"
                    variant="outline"
                    disabled={testingComment || !testPostText || !formData.aiCommentInstructions}
                    onClick={async () => {
                      setTestingComment(true);
                      setTestCommentResult(null);
                      try {
                        const result = await apiClient.testAiComment(
                          new TestAiCommentCommand({
                            postText: testPostText,
                            instructions: formData.aiCommentInstructions,
                          })
                        );
                        setTestCommentResult(result.generatedComment ?? "");
                      } catch (err) {
                        console.error(err);
                      } finally {
                        setTestingComment(false);
                      }
                    }}
                  >
                    {testingComment && <Loader2 className="mr-2 h-3 w-3 animate-spin" />}
                    Generar Comentario
                  </Button>
                  {testCommentResult && (
                    <div className="rounded-lg bg-background border p-3">
                      <p className="text-xs text-muted-foreground mb-1">Comentario generado:</p>
                      <p className="text-sm">{testCommentResult}</p>
                    </div>
                  )}
                </div>
              </div>
            )}
          </div>
        </div>

        <div className="flex justify-end gap-3">
          <Button
            type="button"
            variant="outline"
            onClick={() => navigate("/feeds")}
          >
            Cancelar
          </Button>
          <Button type="submit" disabled={loading}>
            {loading && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
            Guardar Cambios
          </Button>
        </div>
      </form>
    </div>
  );
}
