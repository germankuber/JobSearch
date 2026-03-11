import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, Loader2, HelpCircle, Check, X } from "lucide-react";
import {
  Button,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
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
    scope: FormQuestionScope.Provider,
  });
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    const fetchQuestions = async () => {
      if (!configurationId) return;

      try {
        const response = await apiClient.getQuestionsByConfiguration(configurationId);
        setConfigurationName(response.configurationName || "");
        setQuestions(response.questions || []);
      } catch (err) {
        setError("Error al cargar las preguntas");
        console.error(err);
      } finally {
        setLoading(false);
      }
    };

    fetchQuestions();
  }, [configurationId]);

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
        <div className="rounded-xl border bg-card">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead className="w-[300px]">Pregunta</TableHead>
                <TableHead>Tipo</TableHead>
                <TableHead>Estado</TableHead>
                <TableHead>Alcance</TableHead>
                <TableHead>Respuesta</TableHead>
                <TableHead className="w-[120px]">Acciones</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {questions.map((question) => (
                <TableRow key={question.id}>
                  <TableCell className="font-medium">
                    {question.questionText}
                  </TableCell>
                  <TableCell className="text-muted-foreground">
                    {question.fieldType}
                  </TableCell>
                  <TableCell>{getStatusBadge(question.status)}</TableCell>
                  <TableCell>{getScopeBadge(question.scope)}</TableCell>
                  <TableCell>
                    {editingId === question.id ? (
                      <div className="flex flex-col gap-2">
                        {question.options && question.options.length > 0 ? (
                          <select
                            value={editForm.answer}
                            onChange={(e) =>
                              setEditForm({ ...editForm, answer: e.target.value })
                            }
                            className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                          >
                            <option value="">Seleccionar...</option>
                            {question.options.map((opt) => (
                              <option key={opt} value={opt}>
                                {opt}
                              </option>
                            ))}
                          </select>
                        ) : (
                          <input
                            type="text"
                            value={editForm.answer}
                            onChange={(e) =>
                              setEditForm({ ...editForm, answer: e.target.value })
                            }
                            className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                            placeholder="Escribe tu respuesta..."
                          />
                        )}
                        <select
                          value={editForm.scope}
                          onChange={(e) =>
                            setEditForm({
                              ...editForm,
                              scope: e.target.value as FormQuestionScope,
                            })
                          }
                          className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                        >
                          <option value={FormQuestionScope.Provider}>
                            Global (todos los trabajos)
                          </option>
                          <option value={FormQuestionScope.Configuration}>
                            Solo esta configuración
                          </option>
                        </select>
                      </div>
                    ) : (
                      <span className="text-muted-foreground">
                        {question.answer || "-"}
                      </span>
                    )}
                  </TableCell>
                  <TableCell>
                    {editingId === question.id ? (
                      <div className="flex gap-1">
                        <Button
                          variant="ghost"
                          size="icon"
                          onClick={() => saveAnswer(question.id!)}
                          disabled={saving || !editForm.answer}
                        >
                          {saving ? (
                            <Loader2 className="h-4 w-4 animate-spin" />
                          ) : (
                            <Check className="h-4 w-4 text-green-500" />
                          )}
                        </Button>
                        <Button
                          variant="ghost"
                          size="icon"
                          onClick={cancelEditing}
                          disabled={saving}
                        >
                          <X className="h-4 w-4 text-red-500" />
                        </Button>
                      </div>
                    ) : (
                      <Button
                        variant="outline"
                        size="sm"
                        onClick={() => startEditing(question)}
                      >
                        {question.status === FormQuestionStatus.Pending
                          ? "Responder"
                          : "Editar"}
                      </Button>
                    )}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}
    </div>
  );
}
