import { useState, useEffect } from "react";
import { Loader2, X, Plus, Brain, FlaskConical, CheckCircle, XCircle, Linkedin } from "lucide-react";
import { Button, Switch, Slider } from "@/shared/ui";
import { apiClient, JobAlertProviderDto, TestJobAlertFilteringCommand } from "@/shared/api";

const LINKEDIN_PROVIDER_NAME = "LinkedInGuestApi";

export interface JobAlertFormData {
  name: string;
  description: string;
  providerIds: string[];
  includeKeywords: string[];
  excludeKeywords: string[];
  aiFilteringPrompt: string;
  scoreThreshold: number;
  isActive: boolean;
  linkedInSearchUrl: string;
  linkedInKeywords: string;
  linkedInLocation: string;
}

export const defaultJobAlertFormData: JobAlertFormData = {
  name: "",
  description: "",
  providerIds: [],
  includeKeywords: [],
  excludeKeywords: [],
  aiFilteringPrompt: "",
  scoreThreshold: 70,
  isActive: true,
  linkedInSearchUrl: "",
  linkedInKeywords: "",
  linkedInLocation: "",
};

interface JobAlertConfigFormProps {
  initialData?: JobAlertFormData;
  onSubmit: (data: JobAlertFormData) => Promise<void>;
  onCancel: () => void;
  submitLabel: string;
  isSubmitting: boolean;
}

export function JobAlertConfigForm({
  initialData = defaultJobAlertFormData,
  onSubmit,
  onCancel,
  submitLabel,
  isSubmitting,
}: JobAlertConfigFormProps) {
  const [formData, setFormData] = useState<JobAlertFormData>(initialData);
  const [providers, setProviders] = useState<JobAlertProviderDto[]>([]);
  const [loadingProviders, setLoadingProviders] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [keywordInput, setKeywordInput] = useState("");
  const [excludeKeywordInput, setExcludeKeywordInput] = useState("");
  const [testJobPosting, setTestJobPosting] = useState("");
  const [testingFiltering, setTestingFiltering] = useState(false);
  const [testResult, setTestResult] = useState<{
    score: number;
    passed: boolean;
    reasoning: string | null;
  } | null>(null);

  useEffect(() => {
    loadProviders();
  }, []);

  useEffect(() => {
    setFormData(initialData);
  }, [initialData]);

  const loadProviders = async () => {
    try {
      const response = await apiClient.getAllJobAlertProviders();
      setProviders(response.providers || []);
    } catch (err) {
      console.error("Error loading providers:", err);
      setError("Error al cargar los providers");
    } finally {
      setLoadingProviders(false);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    if (!formData.name.trim()) {
      setError("El nombre es requerido");
      return;
    }

    if (formData.providerIds.length === 0) {
      setError("Debes seleccionar al menos un provider");
      return;
    }

    if (isLinkedInSelected) {
      const hasUrl = formData.linkedInSearchUrl.trim().length > 0;
      const hasKeywordsOrLocation =
        formData.linkedInKeywords.trim().length > 0 ||
        formData.linkedInLocation.trim().length > 0;

      if (!hasUrl && !hasKeywordsOrLocation) {
        setError("LinkedIn requiere una URL de busqueda o keywords/location");
        return;
      }
    }

    setError(null);

    try {
      await onSubmit(formData);
    } catch (err) {
      setError("Error al guardar la configuracion");
      console.error(err);
    }
  };

  const toggleProvider = (providerId: string) => {
    setFormData(prev => ({
      ...prev,
      providerIds: prev.providerIds.includes(providerId)
        ? prev.providerIds.filter(id => id !== providerId)
        : [...prev.providerIds, providerId]
    }));
  };

  const addKeyword = (type: 'include' | 'exclude') => {
    const input = type === 'include' ? keywordInput : excludeKeywordInput;
    const trimmed = input.trim();

    if (!trimmed) return;

    const field = type === 'include' ? 'includeKeywords' : 'excludeKeywords';

    if (!formData[field].includes(trimmed)) {
      setFormData(prev => ({
        ...prev,
        [field]: [...prev[field], trimmed]
      }));
    }

    if (type === 'include') {
      setKeywordInput("");
    } else {
      setExcludeKeywordInput("");
    }
  };

  const removeKeyword = (keyword: string, type: 'include' | 'exclude') => {
    const field = type === 'include' ? 'includeKeywords' : 'excludeKeywords';
    setFormData(prev => ({
      ...prev,
      [field]: prev[field].filter(k => k !== keyword)
    }));
  };

  const handleKeyDown = (e: React.KeyboardEvent, type: 'include' | 'exclude') => {
    if (e.key === 'Enter') {
      e.preventDefault();
      addKeyword(type);
    }
  };

  const handleTestFiltering = async () => {
    if (!testJobPosting.trim() || !formData.aiFilteringPrompt.trim()) return;

    setTestingFiltering(true);
    setTestResult(null);

    try {
      const command = new TestJobAlertFilteringCommand({
        jobPostingText: testJobPosting,
        aiFilteringPrompt: formData.aiFilteringPrompt,
        threshold: formData.scoreThreshold,
      });
      const result = await apiClient.testJobAlertFiltering(command);
      setTestResult({
        score: result.score ?? 0,
        passed: result.passed ?? false,
        reasoning: result.reasoning ?? null,
      });
    } catch (err) {
      console.error("Error testing AI filtering:", err);
    } finally {
      setTestingFiltering(false);
    }
  };

  const linkedInProviderId = providers.find(
    (p) => p.name === LINKEDIN_PROVIDER_NAME,
  )?.id;
  const isLinkedInSelected =
    !!linkedInProviderId && formData.providerIds.includes(linkedInProviderId);

  if (loadingProviders) {
    return (
      <div className="flex items-center justify-center h-64">
        <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
      </div>
    );
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-6">
      {/* Basic Info */}
      <div className="rounded-lg border p-6 space-y-4">
        <h2 className="text-lg font-semibold">Informacion Basica</h2>

        <div className="space-y-2">
          <label className="text-sm font-medium">Nombre *</label>
          <input
            type="text"
            value={formData.name}
            onChange={(e) => setFormData(prev => ({ ...prev, name: e.target.value }))}
            placeholder="Ej: Alertas de trabajos Web3"
            className="w-full rounded-md border border-input bg-background px-3 py-2 text-sm"
          />
        </div>

        <div className="space-y-2">
          <label className="text-sm font-medium">Descripcion</label>
          <textarea
            value={formData.description}
            onChange={(e) => setFormData(prev => ({ ...prev, description: e.target.value }))}
            placeholder="Descripcion de la alerta..."
            className="w-full rounded-md border border-input bg-background px-3 py-2 text-sm min-h-[80px]"
          />
        </div>

        <div className="flex items-center gap-2">
          <Switch
            checked={formData.isActive}
            onChange={(checked) => setFormData(prev => ({ ...prev, isActive: checked }))}
            label="Alerta activa"
          />
        </div>
      </div>

      {/* Providers */}
      <div className="rounded-lg border p-6 space-y-4">
        <h2 className="text-lg font-semibold">Providers de Trabajo</h2>
        <p className="text-sm text-muted-foreground">
          Selecciona de que fuentes quieres obtener ofertas de trabajo
        </p>

        {providers.length === 0 ? (
          <p className="text-sm text-muted-foreground">No hay providers disponibles</p>
        ) : (
          <div className="grid gap-3">
            {providers.map((provider) => (
              <div
                key={provider.id}
                className={`flex items-center justify-between p-4 rounded-lg border cursor-pointer transition-colors ${
                  formData.providerIds.includes(provider.id || "")
                    ? "border-primary bg-primary/5"
                    : "hover:bg-muted/50"
                }`}
                onClick={() => toggleProvider(provider.id || "")}
              >
                <div className="flex-1">
                  <div className="font-medium">{provider.name}</div>
                  {provider.description && (
                    <div className="text-sm text-muted-foreground">{provider.description}</div>
                  )}
                  <div className="text-xs text-muted-foreground mt-1">
                    Tipo: {provider.fetchType} | {provider.url}
                  </div>
                </div>
                <div onClick={(e) => e.stopPropagation()}>
                  <Switch
                    checked={formData.providerIds.includes(provider.id || "")}
                    onChange={() => toggleProvider(provider.id || "")}
                  />
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {/* LinkedIn search params (only when LinkedIn provider is selected) */}
      {isLinkedInSelected && (
        <div className="rounded-lg border p-6 space-y-4">
          <div className="flex items-center gap-2">
            <Linkedin className="h-5 w-5 text-blue-600" />
            <h2 className="text-lg font-semibold">Busqueda en LinkedIn</h2>
          </div>
          <p className="text-sm text-muted-foreground">
            Pega una URL de busqueda de LinkedIn O configura keywords y location.
            Si pegas la URL, se usaran sus filtros (incluso los avanzados).
          </p>

          <div className="space-y-2">
            <label className="text-sm font-medium">URL de busqueda (opcional)</label>
            <input
              type="text"
              value={formData.linkedInSearchUrl}
              onChange={(e) =>
                setFormData((prev) => ({ ...prev, linkedInSearchUrl: e.target.value }))
              }
              placeholder="https://www.linkedin.com/jobs/search-results/?keywords=blockchain"
              className="w-full rounded-md border border-input bg-background px-3 py-2 text-sm"
            />
          </div>

          <div className="text-center text-xs text-muted-foreground">- O -</div>

          <div className="grid gap-4 sm:grid-cols-2">
            <div className="space-y-2">
              <label className="text-sm font-medium">Keywords</label>
              <input
                type="text"
                value={formData.linkedInKeywords}
                onChange={(e) =>
                  setFormData((prev) => ({ ...prev, linkedInKeywords: e.target.value }))
                }
                placeholder="Ej: blockchain engineer"
                className="w-full rounded-md border border-input bg-background px-3 py-2 text-sm"
              />
            </div>
            <div className="space-y-2">
              <label className="text-sm font-medium">Location</label>
              <input
                type="text"
                value={formData.linkedInLocation}
                onChange={(e) =>
                  setFormData((prev) => ({ ...prev, linkedInLocation: e.target.value }))
                }
                placeholder="Ej: Remote, Argentina"
                className="w-full rounded-md border border-input bg-background px-3 py-2 text-sm"
              />
            </div>
          </div>
        </div>
      )}

      {/* Keywords */}
      <div className="rounded-lg border p-6 space-y-4">
        <h2 className="text-lg font-semibold">Filtro de Palabras Clave</h2>

        {/* Include Keywords */}
        <div className="space-y-2">
          <label className="text-sm font-medium text-green-600">Palabras a incluir</label>
          <p className="text-xs text-muted-foreground">
            Solo se procesaran ofertas que contengan alguna de estas palabras
          </p>
          <div className="flex gap-2">
            <input
              type="text"
              value={keywordInput}
              onChange={(e) => setKeywordInput(e.target.value)}
              onKeyDown={(e) => handleKeyDown(e, 'include')}
              placeholder="Agregar palabra clave..."
              className="flex-1 rounded-md border border-input bg-background px-3 py-2 text-sm"
            />
            <Button type="button" variant="outline" size="icon" onClick={() => addKeyword('include')}>
              <Plus className="h-4 w-4" />
            </Button>
          </div>
          <div className="flex flex-wrap gap-2">
            {formData.includeKeywords.map((keyword) => (
              <span
                key={keyword}
                className="inline-flex items-center gap-1 px-2 py-1 rounded-full bg-green-500/20 text-green-600 text-sm"
              >
                {keyword}
                <button
                  type="button"
                  onClick={() => removeKeyword(keyword, 'include')}
                  className="hover:text-green-800"
                >
                  <X className="h-3 w-3" />
                </button>
              </span>
            ))}
          </div>
        </div>

        {/* Exclude Keywords */}
        <div className="space-y-2">
          <label className="text-sm font-medium text-red-600">Palabras a excluir</label>
          <p className="text-xs text-muted-foreground">
            Se omitiran ofertas que contengan alguna de estas palabras
          </p>
          <div className="flex gap-2">
            <input
              type="text"
              value={excludeKeywordInput}
              onChange={(e) => setExcludeKeywordInput(e.target.value)}
              onKeyDown={(e) => handleKeyDown(e, 'exclude')}
              placeholder="Agregar palabra a excluir..."
              className="flex-1 rounded-md border border-input bg-background px-3 py-2 text-sm"
            />
            <Button type="button" variant="outline" size="icon" onClick={() => addKeyword('exclude')}>
              <Plus className="h-4 w-4" />
            </Button>
          </div>
          <div className="flex flex-wrap gap-2">
            {formData.excludeKeywords.map((keyword) => (
              <span
                key={keyword}
                className="inline-flex items-center gap-1 px-2 py-1 rounded-full bg-red-500/20 text-red-600 text-sm"
              >
                {keyword}
                <button
                  type="button"
                  onClick={() => removeKeyword(keyword, 'exclude')}
                  className="hover:text-red-800"
                >
                  <X className="h-3 w-3" />
                </button>
              </span>
            ))}
          </div>
        </div>
      </div>

      {/* AI Filtering */}
      <div className="rounded-lg border p-6 space-y-4">
        <div className="flex items-center gap-2">
          <Brain className="h-5 w-5 text-purple-500" />
          <h2 className="text-lg font-semibold">Filtrado con IA</h2>
        </div>

        <div className="space-y-2">
          <label className="text-sm font-medium">Prompt de filtrado</label>
          <p className="text-xs text-muted-foreground">
            Instrucciones para que la IA evalúe las ofertas de trabajo
          </p>
          <textarea
            value={formData.aiFilteringPrompt}
            onChange={(e) => setFormData(prev => ({ ...prev, aiFilteringPrompt: e.target.value }))}
            placeholder="Ej: Evalua si esta oferta de trabajo es relevante para un desarrollador senior con experiencia en blockchain, ZK proofs y Rust. Considera el nivel de senioridad, las tecnologias mencionadas y si es remoto..."
            className="w-full rounded-md border border-input bg-background px-3 py-2 text-sm min-h-[120px]"
          />
        </div>

        <div className="space-y-2">
          <div className="flex items-center justify-between">
            <label className="text-sm font-medium">Umbral de puntuacion minima</label>
            <span className="text-sm font-bold text-purple-500">{formData.scoreThreshold}%</span>
          </div>
          <p className="text-xs text-muted-foreground">
            Solo se consideraran ofertas con puntuacion igual o superior
          </p>
          <Slider
            value={formData.scoreThreshold}
            onChange={(value) => setFormData(prev => ({ ...prev, scoreThreshold: value }))}
            min={0}
            max={100}
            step={5}
          />
        </div>

        {/* Test AI Filtering */}
        {formData.aiFilteringPrompt.trim() && (
          <div className="space-y-3 pt-4 border-t">
            <div className="flex items-center gap-2">
              <FlaskConical className="h-4 w-4 text-purple-500" />
              <label className="text-sm font-medium">Probar filtrado</label>
            </div>
            <p className="text-xs text-muted-foreground">
              Pega una oferta de trabajo para probar como la evalua la IA
            </p>
            <textarea
              value={testJobPosting}
              onChange={(e) => setTestJobPosting(e.target.value)}
              placeholder="Pega aqui el texto de una oferta de trabajo para probar..."
              className="w-full rounded-md border border-input bg-background px-3 py-2 text-sm min-h-[100px]"
            />
            <Button
              type="button"
              variant="outline"
              onClick={handleTestFiltering}
              disabled={testingFiltering || !testJobPosting.trim()}
            >
              {testingFiltering ? (
                <Loader2 className="mr-2 h-4 w-4 animate-spin" />
              ) : (
                <FlaskConical className="mr-2 h-4 w-4" />
              )}
              Probar
            </Button>

            {testResult && (
              <div className={`rounded-lg p-4 ${testResult.passed ? 'bg-green-500/10 border border-green-500/20' : 'bg-red-500/10 border border-red-500/20'}`}>
                <div className="flex items-center gap-2 mb-2">
                  {testResult.passed ? (
                    <CheckCircle className="h-5 w-5 text-green-500" />
                  ) : (
                    <XCircle className="h-5 w-5 text-red-500" />
                  )}
                  <span className={`font-semibold ${testResult.passed ? 'text-green-600' : 'text-red-600'}`}>
                    Puntuacion: {testResult.score}%
                  </span>
                  <span className={`text-sm ${testResult.passed ? 'text-green-600' : 'text-red-600'}`}>
                    ({testResult.passed ? 'Pasa el umbral' : 'No pasa el umbral'})
                  </span>
                </div>
                {testResult.reasoning && (
                  <p className="text-sm text-muted-foreground">{testResult.reasoning}</p>
                )}
              </div>
            )}
          </div>
        )}
      </div>

      {/* Error */}
      {error && (
        <div className="rounded-lg border border-red-500/20 bg-red-500/10 p-4 text-red-500 text-sm">
          {error}
        </div>
      )}

      {/* Actions */}
      <div className="flex justify-end gap-4">
        <Button type="button" variant="outline" onClick={onCancel}>
          Cancelar
        </Button>
        <Button type="submit" disabled={isSubmitting}>
          {isSubmitting && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
          {submitLabel}
        </Button>
      </div>
    </form>
  );
}
