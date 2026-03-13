import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, Loader2, HelpCircle, Check, X, Trash2, Edit3, Save, LayoutGrid, List, ChevronLeft, ChevronRight, ExternalLink } from "lucide-react";
import {
  Button,
  RadioGroup,
  SimpleSelect,
  Switch,
} from "@/shared/ui";
import {
  apiClient,
  ConfigurationFormQuestionDto,
  FormQuestionScope,
  FormQuestionStatus,
  AnswerFormQuestionRequest,
} from "@/shared/api";
import { CardModeQuestions } from "./CardModeQuestions";
import { AnswerToolbar } from "./AnswerToolbar";
import { AppliedJobStatus } from "@/shared/api";

interface AppliedJobInfo {
  id: string;
  jobTitle?: string;
  company?: string;
  status: AppliedJobStatus;
}

interface QuestionWithAppliedJobs {
  id?: string;
  questionText?: string;
  fieldType?: string;
  options?: string[];
  answer?: string;
  status?: FormQuestionStatus;
  scope?: FormQuestionScope;
  firstSeenAt?: Date;
  validationError?: string;
  isRequired?: boolean;
  appliedJobs?: AppliedJobInfo[];
}

interface BulkEditForm {
  answer: string;
  scope: FormQuestionScope;
}

export function ConfigurationQuestionsPage() {
  const navigate = useNavigate();
  const { configurationId } = useParams<{ configurationId: string }>();
  const [configurationName, setConfigurationName] = useState("");
  const [questions, setQuestions] = useState<QuestionWithAppliedJobs[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [editForm, setEditForm] = useState({
    answer: "",
    scope: FormQuestionScope.Provider as FormQuestionScope,
  });
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState<string | null>(null);
  const [showOnlyPending, setShowOnlyPending] = useState(true);
  const [cardMode, setCardMode] = useState(false);

  // Pagination
  const [page, setPage] = useState(1);
  const [pageSize] = useState(10);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);

  // Bulk edit mode
  const [bulkEditMode, setBulkEditMode] = useState(false);
  const [bulkEditForms, setBulkEditForms] = useState<Record<string, BulkEditForm>>({});
  const [savingAll, setSavingAll] = useState(false);
  const [saveProgress, setSaveProgress] = useState({ current: 0, total: 0 });

  const fetchQuestions = async () => {
    if (!configurationId) return;
    setLoading(true);

    try {
      // Use direct fetch with pagination params - will work once backend is running
      const params = new URLSearchParams();
      params.append("onlyPending", String(showOnlyPending));
      params.append("page", String(page));
      params.append("pageSize", String(pageSize));

      const response = await fetch(`/api/configurations/${configurationId}/questions?${params.toString()}`);
      if (!response.ok) throw new Error("Error fetching questions");

      const data = await response.json();
      setConfigurationName(data.configurationName || "");
      setQuestions(data.questions || []);
      setTotalCount(data.totalCount || 0);
      setTotalPages(data.totalPages || 0);
    } catch (err) {
      setError("Error al cargar las preguntas");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchQuestions();
  }, [configurationId, showOnlyPending, page]);

  // Initialize bulk edit forms when entering bulk mode or when questions change
  const enterBulkEditMode = () => {
    const forms: Record<string, BulkEditForm> = {};
    questions.forEach((q) => {
      if (q.id) {
        forms[q.id] = {
          answer: q.answer || "",
          scope: q.scope || FormQuestionScope.Provider,
        };
      }
    });
    setBulkEditForms(forms);
    setBulkEditMode(true);
    setEditingId(null);
  };

  const exitBulkEditMode = () => {
    setBulkEditMode(false);
    setBulkEditForms({});
  };

  const updateBulkForm = (questionId: string, field: keyof BulkEditForm, value: string | FormQuestionScope) => {
    setBulkEditForms((prev) => ({
      ...prev,
      [questionId]: {
        ...prev[questionId],
        [field]: value,
      },
    }));
  };

  const saveAllAnswers = async () => {
    const questionsToSave = questions.filter((q) => {
      if (!q.id) return false;
      const form = bulkEditForms[q.id];
      // Only save if answer is provided and different from original or was empty
      return form && form.answer && (form.answer !== q.answer || !q.answer);
    });

    if (questionsToSave.length === 0) {
      setError("No hay cambios para guardar");
      return;
    }

    setSavingAll(true);
    setSaveProgress({ current: 0, total: questionsToSave.length });

    try {
      for (let i = 0; i < questionsToSave.length; i++) {
        const question = questionsToSave[i];
        const form = bulkEditForms[question.id!];

        const request = new AnswerFormQuestionRequest({
          answer: form.answer,
          scope: form.scope,
          providerId: form.scope === FormQuestionScope.Provider ? "11111111-1111-1111-1111-111111111111" : undefined,
          configurationId: form.scope === FormQuestionScope.Configuration ? configurationId : undefined,
        });

        await apiClient.answerFormQuestion(question.id!, request);
        setSaveProgress({ current: i + 1, total: questionsToSave.length });
      }

      // Refresh questions and exit bulk mode
      await fetchQuestions();
      exitBulkEditMode();
    } catch (err) {
      setError("Error al guardar las respuestas");
      console.error(err);
    } finally {
      setSavingAll(false);
      setSaveProgress({ current: 0, total: 0 });
    }
  };

  const startEditing = (question: QuestionWithAppliedJobs) => {
    setEditingId(question.id || null);
    setEditForm({
      answer: question.answer || "",
      scope: question.scope || FormQuestionScope.Provider,
    });
  };

  const cancelEditing = () => {
    setEditingId(null);
    setEditForm({ answer: "", scope: FormQuestionScope.Provider });
  };

  const saveAnswer = async (questionId: string) => {
    setSaving(true);
    try {
      const request = new AnswerFormQuestionRequest({
        answer: editForm.answer,
        scope: editForm.scope,
        providerId: editForm.scope === FormQuestionScope.Provider ? "11111111-1111-1111-1111-111111111111" : undefined,
        configurationId: editForm.scope === FormQuestionScope.Configuration ? configurationId : undefined,
      });

      await apiClient.answerFormQuestion(questionId, request);

      // Refresh questions with pagination
      await fetchQuestions();
      setEditingId(null);
    } catch (err) {
      setError("Error al guardar la respuesta");
      console.error(err);
    } finally {
      setSaving(false);
    }
  };

  const deleteQuestion = async (questionId: string) => {
    if (!confirm("¿Estás seguro de que deseas eliminar esta pregunta?")) return;

    setDeleting(questionId);
    try {
      await apiClient.deleteFormQuestion(questionId);
      await fetchQuestions();
    } catch (err) {
      setError("Error al eliminar la pregunta");
      console.error(err);
    } finally {
      setDeleting(null);
    }
  };

  const getStatusBadge = (status: FormQuestionStatus | undefined) => {
    // Note: AnswerInvalid = 3 will be available after API client regeneration
    const statusValue = status as unknown as number | undefined;

    if (statusValue === (FormQuestionStatus.Answered as unknown as number)) {
      return (
        <span className="inline-flex items-center rounded-full bg-green-500/10 px-2.5 py-0.5 text-xs font-medium text-green-500">
          Respondida
        </span>
      );
    }
    if (statusValue === (FormQuestionStatus.Skipped as unknown as number)) {
      return (
        <span className="inline-flex items-center rounded-full bg-yellow-500/10 px-2.5 py-0.5 text-xs font-medium text-yellow-500">
          Omitida
        </span>
      );
    }
    if (statusValue === 3) { // AnswerInvalid
      return (
        <span className="inline-flex items-center rounded-full bg-red-500/10 px-2.5 py-0.5 text-xs font-medium text-red-500">
          Respuesta Invalida
        </span>
      );
    }
    return (
      <span className="inline-flex items-center rounded-full bg-orange-500/10 px-2.5 py-0.5 text-xs font-medium text-orange-500">
        Pendiente
      </span>
    );
  };

  const getScopeBadge = (scope: FormQuestionScope | undefined) => {
    switch (scope) {
      case FormQuestionScope.Provider:
        return (
          <span className="inline-flex items-center rounded-full bg-blue-500/10 px-2.5 py-0.5 text-xs font-medium text-blue-500">
            Global
          </span>
        );
      case FormQuestionScope.Configuration:
        return (
          <span className="inline-flex items-center rounded-full bg-purple-500/10 px-2.5 py-0.5 text-xs font-medium text-purple-500">
            Configuracion
          </span>
        );
      default:
        return (
          <span className="inline-flex items-center rounded-full bg-gray-500/10 px-2.5 py-0.5 text-xs font-medium text-gray-500">
            Sin asignar
          </span>
        );
    }
  };

  const scopeOptions = [
    {
      value: FormQuestionScope.Provider,
      label: "Global",
      description: "Aplica a todos los trabajos de LinkedIn",
    },
    {
      value: FormQuestionScope.Configuration,
      label: "Esta configuracion",
      description: "Solo aplica a esta busqueda especifica",
    },
  ];

  const pendingCount = questions.filter(q => q.status === FormQuestionStatus.Pending).length;
  const changedCount = bulkEditMode
    ? questions.filter((q) => {
        if (!q.id) return false;
        const form = bulkEditForms[q.id];
        return form && form.answer && (form.answer !== q.answer || !q.answer);
      }).length
    : 0;

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-4">
        <Button
          variant="ghost"
          size="icon"
          onClick={() => navigate("/configurations")}
        >
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
            <HelpCircle className="h-5 w-5 text-primary" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Preguntas de {configurationName}</h1>
            <p className="text-sm text-muted-foreground">
              {pendingCount > 0
                ? `${pendingCount} pregunta${pendingCount > 1 ? "s" : ""} pendiente${pendingCount > 1 ? "s" : ""}`
                : "Todas las preguntas respondidas"}
            </p>
          </div>
        </div>
        <div className="ml-auto flex items-center gap-4">
          {!cardMode && (
            <>
              <Switch
                checked={showOnlyPending}
                onChange={setShowOnlyPending}
                label="Solo pendientes"
              />
              {!bulkEditMode && questions.length > 0 && (
                <Button variant="outline" onClick={enterBulkEditMode}>
                  <Edit3 className="h-4 w-4 mr-2" />
                  Editar todas
                </Button>
              )}
              {bulkEditMode && (
                <Button variant="outline" onClick={exitBulkEditMode}>
                  <X className="h-4 w-4 mr-2" />
                  Cancelar
                </Button>
              )}
            </>
          )}
          {/* Card Mode Toggle */}
          {questions.length > 0 && !bulkEditMode && (
            <Button
              variant={cardMode ? "default" : "outline"}
              onClick={() => setCardMode(!cardMode)}
            >
              {cardMode ? (
                <>
                  <List className="h-4 w-4 mr-2" />
                  Modo Lista
                </>
              ) : (
                <>
                  <LayoutGrid className="h-4 w-4 mr-2" />
                  Modo Cards
                </>
              )}
            </Button>
          )}
        </div>
      </div>

      {loading && (
        <div className="flex items-center justify-center py-12">
          <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
        </div>
      )}

      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-6">
          <p className="text-destructive">{error}</p>
          <Button
            variant="ghost"
            size="sm"
            className="mt-2"
            onClick={() => setError(null)}
          >
            Cerrar
          </Button>
        </div>
      )}

      {!loading && !error && questions.length === 0 && (
        <div className="rounded-xl border bg-card p-6 text-center">
          <p className="text-muted-foreground">
            No hay preguntas registradas para esta configuracion.
          </p>
        </div>
      )}

      {/* Card Mode */}
      {!loading && !error && questions.length > 0 && cardMode && (
        <CardModeQuestions
          questions={questions as unknown as ConfigurationFormQuestionDto[]}
          configurationId={configurationId!}
          onComplete={() => {
            setCardMode(false);
            fetchQuestions();
          }}
          onExit={() => setCardMode(false)}
        />
      )}

      {/* List Mode */}
      {!loading && !error && questions.length > 0 && !cardMode && (
        <div className="space-y-4">
          {questions.map((question) => (
            <div
              key={question.id}
              className="rounded-xl border bg-card p-6 transition-all hover:border-primary/30"
            >
              <div className="flex items-start justify-between gap-4">
                <div className="flex-1">
                  <div className="flex items-center gap-3 mb-2">
                    <h3 className="font-medium text-foreground">
                      {question.questionText}
                    </h3>
                    {(question as { isRequired?: boolean }).isRequired !== false ? (
                      <span className="inline-flex items-center rounded-full bg-red-500/10 px-2 py-0.5 text-xs font-medium text-red-500">
                        Requerido
                      </span>
                    ) : (
                      <span className="inline-flex items-center rounded-full bg-gray-500/10 px-2 py-0.5 text-xs font-medium text-gray-500">
                        Opcional
                      </span>
                    )}
                    {getStatusBadge(question.status)}
                    {getScopeBadge(question.scope)}
                  </div>
                  <p className="text-sm text-muted-foreground mb-2">
                    Tipo: {question.fieldType}
                  </p>
                  {/* Show validation error if present */}
                  {(question as { validationError?: string }).validationError && (
                    <div className="mb-4 p-3 rounded-lg bg-red-500/10 border border-red-500/20">
                      <p className="text-sm text-red-500">
                        <span className="font-medium">Error de LinkedIn: </span>
                        {(question as { validationError?: string }).validationError}
                      </p>
                    </div>
                  )}

                  {/* Applied Jobs related to this question */}
                  {question.appliedJobs && question.appliedJobs.length > 0 && (
                    <div className="mb-4">
                      <p className="text-xs text-muted-foreground mb-2">
                        Relacionada con {question.appliedJobs.length} aplicacion{question.appliedJobs.length !== 1 ? "es" : ""}:
                      </p>
                      <div className="flex flex-wrap gap-2">
                        {question.appliedJobs.slice(0, 5).map((job) => (
                          <a
                            key={job.id}
                            href={`/applied-jobs/${job.id}`}
                            target="_blank"
                            rel="noopener noreferrer"
                            className="inline-flex items-center gap-1 rounded-lg bg-muted px-2 py-1 text-xs hover:bg-muted/80 transition-colors"
                          >
                            <ExternalLink className="h-3 w-3" />
                            {job.jobTitle || job.company || "Sin titulo"}
                          </a>
                        ))}
                        {question.appliedJobs.length > 5 && (
                          <span className="inline-flex items-center rounded-lg bg-muted px-2 py-1 text-xs text-muted-foreground">
                            +{question.appliedJobs.length - 5} mas
                          </span>
                        )}
                      </div>
                    </div>
                  )}

                  {/* Bulk Edit Mode */}
                  {bulkEditMode && question.id && (
                    <div className="space-y-4">
                      <div className="space-y-2">
                        <label className="text-sm font-medium text-foreground">
                          Respuesta
                        </label>
                        {question.options && question.options.length > 0 ? (
                          <SimpleSelect
                            options={question.options.map((opt) => ({
                              value: opt,
                              label: opt,
                            }))}
                            value={bulkEditForms[question.id]?.answer || ""}
                            onChange={(value) =>
                              updateBulkForm(question.id!, "answer", value)
                            }
                            placeholder="Seleccionar respuesta..."
                          />
                        ) : (
                          <input
                            type="text"
                            value={bulkEditForms[question.id]?.answer || ""}
                            onChange={(e) =>
                              updateBulkForm(question.id!, "answer", e.target.value)
                            }
                            className="w-full rounded-lg border border-border bg-input px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30"
                            placeholder="Escribe tu respuesta..."
                          />
                        )}
                      </div>

                      <div className="space-y-2">
                        <label className="text-sm font-medium text-foreground">
                          Alcance
                        </label>
                        <RadioGroup
                          options={scopeOptions}
                          value={bulkEditForms[question.id]?.scope || FormQuestionScope.Provider}
                          onChange={(value) =>
                            updateBulkForm(question.id!, "scope", value)
                          }
                          direction="horizontal"
                          size="sm"
                        />
                      </div>
                    </div>
                  )}

                  {/* Single Edit Mode */}
                  {!bulkEditMode && editingId === question.id && (
                    <div className="space-y-4">
                      <div className="space-y-2">
                        <label className="text-sm font-medium text-foreground">
                          Respuesta
                        </label>
                        {question.options && question.options.length > 0 ? (
                          <SimpleSelect
                            options={question.options.map((opt) => ({
                              value: opt,
                              label: opt,
                            }))}
                            value={editForm.answer}
                            onChange={(value) =>
                              setEditForm({ ...editForm, answer: value })
                            }
                            placeholder="Seleccionar respuesta..."
                          />
                        ) : (
                          <input
                            type="text"
                            value={editForm.answer}
                            onChange={(e) =>
                              setEditForm({ ...editForm, answer: e.target.value })
                            }
                            className="w-full rounded-lg border border-border bg-input px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30"
                            placeholder="Escribe tu respuesta..."
                          />
                        )}
                      </div>

                      <div className="space-y-2">
                        <label className="text-sm font-medium text-foreground">
                          Alcance de la respuesta
                        </label>
                        <RadioGroup
                          options={scopeOptions}
                          value={editForm.scope}
                          onChange={(value) =>
                            setEditForm({ ...editForm, scope: value })
                          }
                          direction="horizontal"
                          size="sm"
                        />
                      </div>

                      {/* AI Answer Toolbar - only for text fields (not select) */}
                      {!(question.options && question.options.length > 0) && (
                        <AnswerToolbar
                          answerText={editForm.answer}
                          questionText={question.questionText || ""}
                          onAnswerChange={(answer) =>
                            setEditForm({ ...editForm, answer })
                          }
                          disabled={saving}
                        />
                      )}

                      <div className="flex gap-2 pt-2">
                        <Button
                          onClick={() => saveAnswer(question.id!)}
                          disabled={saving || !editForm.answer}
                        >
                          {saving ? (
                            <Loader2 className="h-4 w-4 animate-spin mr-2" />
                          ) : (
                            <Check className="h-4 w-4 mr-2" />
                          )}
                          Guardar
                        </Button>
                        <Button
                          variant="outline"
                          onClick={cancelEditing}
                          disabled={saving}
                        >
                          <X className="h-4 w-4 mr-2" />
                          Cancelar
                        </Button>
                      </div>
                    </div>
                  )}

                  {/* View Mode */}
                  {!bulkEditMode && editingId !== question.id && (
                    <div className="flex items-center justify-between">
                      <div>
                        {question.answer ? (
                          <p className="text-foreground">
                            <span className="text-muted-foreground">Respuesta: </span>
                            {question.answer}
                          </p>
                        ) : (
                          <p className="text-muted-foreground italic">Sin respuesta</p>
                        )}
                      </div>
                      <div className="flex gap-2">
                        <Button
                          variant="outline"
                          size="sm"
                          onClick={() => startEditing(question)}
                        >
                          {question.status === FormQuestionStatus.Pending
                            ? "Responder"
                            : "Editar"}
                        </Button>
                        <Button
                          variant="outline"
                          size="sm"
                          onClick={() => deleteQuestion(question.id!)}
                          disabled={deleting === question.id}
                          className="text-destructive hover:bg-destructive/10"
                        >
                          {deleting === question.id ? (
                            <Loader2 className="h-4 w-4 animate-spin" />
                          ) : (
                            <Trash2 className="h-4 w-4" />
                          )}
                        </Button>
                      </div>
                    </div>
                  )}
                </div>
              </div>
            </div>
          ))}

          {/* Save All Button - Fixed at bottom in bulk edit mode */}
          {bulkEditMode && (
            <div className="sticky bottom-4 flex justify-center">
              <div className="rounded-xl border bg-card p-4 shadow-lg flex items-center gap-4">
                <span className="text-sm text-muted-foreground">
                  {changedCount} pregunta{changedCount !== 1 ? "s" : ""} con cambios
                </span>
                <Button
                  onClick={saveAllAnswers}
                  disabled={savingAll || changedCount === 0}
                  size="lg"
                >
                  {savingAll ? (
                    <>
                      <Loader2 className="h-4 w-4 animate-spin mr-2" />
                      Guardando {saveProgress.current}/{saveProgress.total}...
                    </>
                  ) : (
                    <>
                      <Save className="h-4 w-4 mr-2" />
                      Guardar todas ({changedCount})
                    </>
                  )}
                </Button>
              </div>
            </div>
          )}

          {/* Pagination */}
          {totalPages > 1 && (
            <div className="flex items-center justify-between pt-4">
              <p className="text-sm text-muted-foreground">
                Pagina {page} de {totalPages} ({totalCount} preguntas)
              </p>
              <div className="flex gap-2">
                <Button
                  variant="outline"
                  size="sm"
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                  disabled={page === 1}
                >
                  <ChevronLeft className="h-4 w-4" />
                  Anterior
                </Button>
                <Button
                  variant="outline"
                  size="sm"
                  onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                  disabled={page === totalPages}
                >
                  Siguiente
                  <ChevronRight className="h-4 w-4" />
                </Button>
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
