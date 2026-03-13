import { useState, useEffect } from "react";
import { Loader2, Zap, Check } from "lucide-react";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogDescription,
  DialogFooter,
  Button,
  Switch,
} from "@/shared/ui";
import { FormQuestionScope, SimilarQuestionByKeywordsDto } from "@/shared/api";

interface SimilarQuestionsPopupProps {
  open: boolean;
  onClose: () => void;
  similarQuestions: SimilarQuestionByKeywordsDto[];
  answer: string;
  scope: FormQuestionScope;
  configurationId?: string;
  onApplied: (count: number) => void;
}

export function SimilarQuestionsPopup({
  open,
  onClose,
  similarQuestions,
  answer,
  scope,
  configurationId,
  onApplied,
}: SimilarQuestionsPopupProps) {
  const [applying, setApplying] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [selectedIds, setSelectedIds] = useState<Set<string>>(new Set());

  // Update selection when questions change
  useEffect(() => {
    const recommended = similarQuestions
      .filter((q) => q.isRecommended && q.id)
      .map((q) => q.id as string);
    setSelectedIds(new Set(recommended));
  }, [similarQuestions]);

  const toggleQuestion = (id: string) => {
    setSelectedIds((prev) => {
      const next = new Set(prev);
      if (next.has(id)) {
        next.delete(id);
      } else {
        next.add(id);
      }
      return next;
    });
  };

  const selectAll = () => {
    const allIds = similarQuestions
      .filter((q) => q.id)
      .map((q) => q.id as string);
    setSelectedIds(new Set(allIds));
  };

  const selectNone = () => {
    setSelectedIds(new Set());
  };

  const handleApply = async () => {
    if (selectedIds.size === 0) return;

    setApplying(true);
    setError(null);

    try {
      const response = await fetch("/api/form-questions/bulk-answer", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          questionIds: Array.from(selectedIds),
          answer,
          scope,
          providerId: scope === FormQuestionScope.Provider ? "11111111-1111-1111-1111-111111111111" : null,
          configurationId: scope === FormQuestionScope.Configuration ? configurationId : null,
        }),
      });

      if (!response.ok) throw new Error("Error applying answers");

      const result = await response.json();
      onApplied(result.totalUpdated);
      onClose();
    } catch (err) {
      setError("Error al aplicar respuestas");
      console.error(err);
    } finally {
      setApplying(false);
    }
  };

  const getScoreColor = (score: number) => {
    if (score >= 95) return "text-green-500";
    if (score >= 90) return "text-emerald-500";
    if (score >= 85) return "text-yellow-500";
    return "text-orange-500";
  };

  const getScoreBg = (score: number) => {
    if (score >= 95) return "bg-green-500/20";
    if (score >= 90) return "bg-emerald-500/20";
    if (score >= 85) return "bg-yellow-500/20";
    return "bg-orange-500/20";
  };

  return (
    <Dialog open={open} onOpenChange={onClose}>
      <DialogContent className="max-w-3xl max-h-[85vh] flex flex-col">
        <DialogHeader>
          <DialogTitle className="flex items-center gap-2">
            <Zap className="h-5 w-5 text-primary" />
            Preguntas similares encontradas ({similarQuestions.length})
          </DialogTitle>
          <DialogDescription>
            Selecciona las preguntas que quieras responder con la misma respuesta
          </DialogDescription>
        </DialogHeader>

        {error && (
          <div className="rounded-lg border border-destructive bg-destructive/10 p-4">
            <p className="text-destructive">{error}</p>
          </div>
        )}

        <div className="flex-1 overflow-hidden flex flex-col gap-4">
          {/* Answer preview */}
          <div className="rounded-lg bg-primary/10 border border-primary/20 p-4">
            <p className="text-sm text-muted-foreground mb-1">Tu respuesta:</p>
            <p className="font-medium text-foreground">{answer}</p>
          </div>

          {similarQuestions.length === 0 ? (
            <div className="text-center py-8 text-muted-foreground">
              No se encontraron preguntas similares
            </div>
          ) : (
            <>
              {/* Select controls */}
              <div className="flex items-center justify-between">
                <span className="text-sm text-muted-foreground">
                  {selectedIds.size} de {similarQuestions.length} seleccionadas
                </span>
                <div className="flex gap-2">
                  <Button variant="ghost" size="sm" onClick={selectAll}>
                    Todas
                  </Button>
                  <Button variant="ghost" size="sm" onClick={selectNone}>
                    Ninguna
                  </Button>
                </div>
              </div>

              {/* Questions list */}
              <div className="flex-1 overflow-y-auto space-y-2 pr-2">
                {similarQuestions.map((question) => {
                  const questionId = question.id || "";
                  const score = question.similarityScore || 0;
                  return (
                    <div
                      key={questionId}
                      className={`rounded-lg border p-4 transition-colors ${
                        selectedIds.has(questionId)
                          ? "border-primary bg-primary/5"
                          : "border-border bg-card"
                      }`}
                    >
                      <div className="flex items-start gap-3">
                        <Switch
                          checked={selectedIds.has(questionId)}
                          onChange={() => toggleQuestion(questionId)}
                        />
                        <div className="flex-1 min-w-0">
                          <p className="text-foreground">{question.questionText}</p>
                          {question.currentAnswer && (
                            <p className="text-sm text-muted-foreground mt-1">
                              Respuesta actual: {question.currentAnswer}
                            </p>
                          )}
                        </div>
                        <div
                          className={`shrink-0 rounded-full px-3 py-1 ${getScoreBg(score)}`}
                        >
                          <span className={`text-sm font-bold ${getScoreColor(score)}`}>
                            {score}%
                          </span>
                        </div>
                      </div>
                    </div>
                  );
                })}
              </div>
            </>
          )}
        </div>

        <DialogFooter className="gap-2">
          <Button variant="outline" onClick={onClose}>
            Cerrar
          </Button>
          {similarQuestions.length > 0 && (
            <Button
              onClick={handleApply}
              disabled={applying || selectedIds.size === 0}
            >
              {applying ? (
                <Loader2 className="h-4 w-4 animate-spin mr-2" />
              ) : (
                <Check className="h-4 w-4 mr-2" />
              )}
              Aplicar a {selectedIds.size} pregunta{selectedIds.size !== 1 ? "s" : ""}
            </Button>
          )}
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
