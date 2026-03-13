import { useState, useEffect } from "react";
import {
  Sparkles,
  Wand2,
  RefreshCw,
  Plus,
  Loader2,
  ChevronDown,
} from "lucide-react";
import {
  Button,
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription,
  DialogFooter,
  SimpleSelect,
} from "@/shared/ui";

interface RewriteConfig {
  id: string;
  name: string;
  description?: string;
  hasPatterns: boolean;
}

interface AnswerToolbarProps {
  answerText: string;
  questionId: string;
  onAnswerChange: (answer: string) => void;
  disabled?: boolean;
}

export function AnswerToolbar({
  answerText,
  questionId,
  onAnswerChange,
  disabled = false,
}: AnswerToolbarProps) {
  const [configs, setConfigs] = useState<RewriteConfig[]>([]);
  const [selectedConfigId, setSelectedConfigId] = useState<string>("");
  const [loadingConfigs, setLoadingConfigs] = useState(true);
  const [language, setLanguage] = useState("English");

  // Operation states
  const [improving, setImproving] = useState(false);
  const [rewriting, setRewriting] = useState(false);
  const [generating, setGenerating] = useState(false);
  const [addingPattern, setAddingPattern] = useState(false);

  // Messages
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  // Dialogs
  const [showConfigSelector, setShowConfigSelector] = useState(false);
  const [createConfigDialogOpen, setCreateConfigDialogOpen] = useState(false);
  const [newConfigName, setNewConfigName] = useState("");
  const [newConfigDescription, setNewConfigDescription] = useState("");
  const [creatingConfig, setCreatingConfig] = useState(false);

  const languageOptions = [
    { value: "English", label: "English" },
    { value: "Spanish", label: "Español" },
  ];

  const fetchConfigs = async () => {
    setLoadingConfigs(true);
    try {
      const response = await fetch("/api/rewrite-configurations");
      if (!response.ok) throw new Error("Error fetching configurations");
      const data = await response.json();
      setConfigs(data.configurations || []);
      if (data.configurations?.length > 0) {
        setSelectedConfigId(data.configurations[0].id);
      }
    } catch (err) {
      console.error(err);
    } finally {
      setLoadingConfigs(false);
    }
  };

  useEffect(() => {
    fetchConfigs();
  }, []);

  const selectedConfig = configs.find((c) => c.id === selectedConfigId);

  const clearMessages = () => {
    setError(null);
    setSuccess(null);
  };

  // Improve (Standardize) - fix grammar and optionally translate
  const handleImprove = async () => {
    if (!answerText.trim()) return;

    setImproving(true);
    clearMessages();

    try {
      const response = await fetch("/api/rewrite-configurations/standardize", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          text: answerText,
          targetLanguage: language,
        }),
      });

      if (!response.ok) {
        const errorData = await response.json();
        throw new Error(errorData.message || "Error improving text");
      }

      const data = await response.json();
      onAnswerChange(data.standardizedText);
      setSuccess("Texto mejorado");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error al mejorar");
      console.error(err);
    } finally {
      setImproving(false);
    }
  };

  // Rewrite following patterns
  const handleRewrite = async () => {
    if (!answerText.trim() || !selectedConfigId) return;

    if (!selectedConfig?.hasPatterns) {
      setError("La configuracion no tiene patrones. Agrega uno primero.");
      return;
    }

    setRewriting(true);
    clearMessages();

    try {
      const response = await fetch("/api/rewrite-configurations/rewrite", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          configurationId: selectedConfigId,
          text: answerText,
          targetLanguage: language,
        }),
      });

      if (!response.ok) {
        const errorData = await response.json();
        throw new Error(errorData.message || "Error rewriting text");
      }

      const data = await response.json();
      onAnswerChange(data.rewrittenText);
      setSuccess("Texto reescrito");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error al reescribir");
      console.error(err);
    } finally {
      setRewriting(false);
    }
  };

  // Generate answer with AI
  const handleGenerate = async () => {
    if (!questionId || !selectedConfigId) return;

    if (!selectedConfig?.hasPatterns) {
      setError("La configuracion no tiene patrones. Agrega uno primero.");
      return;
    }

    setGenerating(true);
    clearMessages();

    try {
      const response = await fetch("/api/rewrite-configurations/answer-question", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          configurationId: selectedConfigId,
          questionId: questionId,
          targetLanguage: language,
        }),
      });

      if (!response.ok) {
        const errorData = await response.json();
        throw new Error(errorData.message || "Error generating answer");
      }

      const data = await response.json();
      onAnswerChange(data.answer);
      setSuccess("Respuesta generada");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error al generar");
      console.error(err);
    } finally {
      setGenerating(false);
    }
  };

  // Add current answer as pattern
  const handleAddAsPattern = async () => {
    if (!answerText.trim() || !selectedConfigId) return;

    setAddingPattern(true);
    clearMessages();

    try {
      const response = await fetch(`/api/rewrite-configurations/${selectedConfigId}/patterns`, {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ newContent: answerText }),
      });

      if (!response.ok) {
        const errorData = await response.json();
        throw new Error(errorData.message || "Error adding pattern");
      }

      // Update local state to reflect patterns were added
      setConfigs((prev) =>
        prev.map((c) =>
          c.id === selectedConfigId ? { ...c, hasPatterns: true } : c
        )
      );

      setSuccess("Patron agregado");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error al agregar patron");
      console.error(err);
    } finally {
      setAddingPattern(false);
    }
  };

  // Create new configuration
  const handleCreateConfig = async () => {
    if (!newConfigName.trim()) return;

    setCreatingConfig(true);
    clearMessages();

    try {
      const response = await fetch("/api/rewrite-configurations", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          name: newConfigName,
          description: newConfigDescription || null,
        }),
      });

      if (!response.ok) throw new Error("Error creating configuration");

      const data = await response.json();
      const newConfig = {
        id: data.id,
        name: data.name,
        description: data.description,
        hasPatterns: false,
      };
      setConfigs((prev) => [newConfig, ...prev]);
      setSelectedConfigId(data.id);
      setCreateConfigDialogOpen(false);
      setNewConfigName("");
      setNewConfigDescription("");
      setSuccess("Configuracion creada");
    } catch (err) {
      setError("Error al crear la configuracion");
      console.error(err);
    } finally {
      setCreatingConfig(false);
    }
  };

  const hasText = answerText.trim().length > 0;
  const hasConfig = configs.length > 0 && selectedConfigId;
  const isProcessing = improving || rewriting || generating || addingPattern;

  if (loadingConfigs) {
    return (
      <div className="flex items-center gap-2 text-sm text-muted-foreground py-2">
        <Loader2 className="h-4 w-4 animate-spin" />
        <span>Cargando...</span>
      </div>
    );
  }

  return (
    <div className="space-y-2">
      {/* Config selector row */}
      <div className="flex items-center gap-2 flex-wrap">
        {configs.length > 0 ? (
          <>
            <div className="flex items-center gap-1">
              <span className="text-xs text-muted-foreground">Config:</span>
              <button
                onClick={() => setShowConfigSelector(!showConfigSelector)}
                className="inline-flex items-center gap-1 text-xs bg-muted hover:bg-muted/80 px-2 py-1 rounded transition-colors"
                disabled={disabled}
              >
                {selectedConfig?.name || "Seleccionar"}
                {!selectedConfig?.hasPatterns && (
                  <span className="text-orange-500">(sin patrones)</span>
                )}
                <ChevronDown className="h-3 w-3" />
              </button>
            </div>
            <div className="flex items-center gap-1 min-w-[100px]">
              <span className="text-xs text-muted-foreground">Idioma:</span>
              <SimpleSelect
                options={languageOptions}
                value={language}
                onChange={setLanguage}
                placeholder="Idioma"
              />
            </div>
          </>
        ) : (
          <button
            onClick={() => setCreateConfigDialogOpen(true)}
            className="text-xs text-primary hover:underline"
            disabled={disabled}
          >
            + Crear configuracion de escritura
          </button>
        )}
      </div>

      {/* Config dropdown */}
      {showConfigSelector && (
        <div className="bg-muted/50 rounded-lg p-2 space-y-1">
          {configs.map((config) => (
            <button
              key={config.id}
              onClick={() => {
                setSelectedConfigId(config.id);
                setShowConfigSelector(false);
              }}
              className={`w-full text-left text-xs px-2 py-1.5 rounded hover:bg-muted transition-colors ${
                config.id === selectedConfigId ? "bg-primary/20 text-primary" : ""
              }`}
            >
              {config.name}
              {!config.hasPatterns && (
                <span className="text-orange-500 ml-1">(sin patrones)</span>
              )}
            </button>
          ))}
          <button
            onClick={() => {
              setShowConfigSelector(false);
              setCreateConfigDialogOpen(true);
            }}
            className="w-full text-left text-xs px-2 py-1.5 rounded hover:bg-muted transition-colors text-primary"
          >
            + Nueva configuracion
          </button>
        </div>
      )}

      {/* Action buttons */}
      <div className="flex items-center gap-2 flex-wrap">
        {/* Improve - only when there's text */}
        <Button
          variant="outline"
          size="sm"
          onClick={handleImprove}
          disabled={disabled || !hasText || isProcessing}
          title="Mejorar ortografia y gramatica"
        >
          {improving ? (
            <Loader2 className="h-3.5 w-3.5 animate-spin mr-1.5" />
          ) : (
            <Wand2 className="h-3.5 w-3.5 mr-1.5" />
          )}
          Mejorar
        </Button>

        {/* Rewrite - only when there's text and config */}
        <Button
          variant="outline"
          size="sm"
          onClick={handleRewrite}
          disabled={disabled || !hasText || !hasConfig || isProcessing}
          title="Reescribir siguiendo patrones"
        >
          {rewriting ? (
            <Loader2 className="h-3.5 w-3.5 animate-spin mr-1.5" />
          ) : (
            <RefreshCw className="h-3.5 w-3.5 mr-1.5" />
          )}
          Reescribir
        </Button>

        {/* Add as pattern - only when there's text and config */}
        <Button
          variant="outline"
          size="sm"
          onClick={handleAddAsPattern}
          disabled={disabled || !hasText || !hasConfig || isProcessing}
          title="Agregar como patron"
        >
          {addingPattern ? (
            <Loader2 className="h-3.5 w-3.5 animate-spin mr-1.5" />
          ) : (
            <Plus className="h-3.5 w-3.5 mr-1.5" />
          )}
          Patron
        </Button>

        {/* Generate - only when there's config */}
        <Button
          variant="default"
          size="sm"
          onClick={handleGenerate}
          disabled={disabled || !hasConfig || isProcessing}
          title="Generar respuesta con IA"
        >
          {generating ? (
            <Loader2 className="h-3.5 w-3.5 animate-spin mr-1.5" />
          ) : (
            <Sparkles className="h-3.5 w-3.5 mr-1.5" />
          )}
          Generar
        </Button>
      </div>

      {/* Messages */}
      {error && (
        <p className="text-xs text-destructive">{error}</p>
      )}
      {success && (
        <p className="text-xs text-green-500">{success}</p>
      )}

      {/* Create Config Dialog */}
      <Dialog open={createConfigDialogOpen} onOpenChange={setCreateConfigDialogOpen}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Nueva Configuracion de Escritura</DialogTitle>
            <DialogDescription>
              Crea una configuracion para definir tu estilo de escritura.
            </DialogDescription>
          </DialogHeader>

          <div className="space-y-4 py-4">
            <div className="space-y-2">
              <label className="text-sm font-medium">Nombre</label>
              <input
                type="text"
                value={newConfigName}
                onChange={(e) => setNewConfigName(e.target.value)}
                placeholder="Mi estilo profesional"
                className="w-full rounded-lg border border-border bg-input px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30"
              />
            </div>
            <div className="space-y-2">
              <label className="text-sm font-medium">Descripcion (opcional)</label>
              <textarea
                value={newConfigDescription}
                onChange={(e) => setNewConfigDescription(e.target.value)}
                placeholder="Para que se usara esta configuracion..."
                rows={3}
                className="w-full rounded-lg border border-border bg-input px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30 resize-none"
              />
            </div>
          </div>

          <DialogFooter>
            <Button variant="outline" onClick={() => setCreateConfigDialogOpen(false)}>
              Cancelar
            </Button>
            <Button
              onClick={handleCreateConfig}
              disabled={creatingConfig || !newConfigName.trim()}
            >
              {creatingConfig && <Loader2 className="h-4 w-4 animate-spin mr-2" />}
              Crear
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  );
}
