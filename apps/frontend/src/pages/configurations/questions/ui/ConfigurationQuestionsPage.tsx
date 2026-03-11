import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, Loader2, HelpCircle, Check, X, Trash2 } from "lucide-react";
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

export function ConfigurationQuestionsPage() {
  const navigate = useNavigate();
  const { configurationId } = useParams<{ configurationId: string }>();
  const [configurationName, setConfigurationName] = useState("");
  const [questions, setQuestions] = useState<ConfigurationFormQuestionDto[]>([]);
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

  const fetchQuestions = async () => {
    if (!configurationId) return;
    setLoading(true);

    try {
      const response = await apiClient.getQuestionsByConfiguration(configurationId, showOnlyPending);
      setConfigurationName(response.configurationName || "");
      setQuestions(response.questions || []);
    } catch (err) {
      setError("Error al cargar las preguntas");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchQuestions();
  }, [configurationId, showOnlyPending]);

  const startEditing = (question: ConfigurationFormQuestionDto) => {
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

      // Refresh questions
      const response = await apiClient.getQuestionsByConfiguration(configurationId!);
      setQuestions(response.questions || []);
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
    switch (status) {
      case FormQuestionStatus.Answered:
        return (
          <span className="inline-flex items-center rounded-full bg-green-500/10 px-2.5 py-0.5 text-xs font-medium text-green-500">
            Respondida
          </span>
        );
      case FormQuestionStatus.Skipped:
        return (
          <span className="inline-flex items-center rounded-full bg-yellow-500/10 px-2.5 py-0.5 text-xs font-medium text-yellow-500">
            Omitida
          </span>
        );
      default:
        return (
          <span className="inline-flex items-center rounded-full bg-orange-500/10 px-2.5 py-0.5 text-xs font-medium text-orange-500">
            Pendiente
          </span>
        );
    }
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
            Configuración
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
      label: "Esta configuración",
      description: "Solo aplica a esta búsqueda específica",
    },
  ];

  const pendingCount = questions.filter(q => q.status === FormQuestionStatus.Pending).length;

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
        <div className="ml-auto">
          <Switch
            checked={showOnlyPending}
            onChange={setShowOnlyPending}
            label="Solo pendientes"
          />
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
        </div>
      )}

      {!loading && !error && questions.length === 0 && (
        <div className="rounded-xl border bg-card p-6 text-center">
          <p className="text-muted-foreground">
            No hay preguntas registradas para esta configuración.
          </p>
        </div>
      )}

      {!loading && !error && questions.length > 0 && (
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
                    {getStatusBadge(question.status)}
                    {getScopeBadge(question.scope)}
                  </div>
                  <p className="text-sm text-muted-foreground mb-4">
                    Tipo: {question.fieldType}
                  </p>

                  {editingId === question.id ? (
                    <div className="space-y-4">
                      {/* Answer input */}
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

                      {/* Scope selection */}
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

                      {/* Actions */}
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
                  ) : (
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
        </div>
      )}
    </div>
  );
}
