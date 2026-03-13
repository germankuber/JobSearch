import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import {
  ArrowLeft,
  Loader2,
  Briefcase,
  CheckCircle,
  XCircle,
  AlertTriangle,
  ExternalLink,
  Ban,
  XOctagon,
  HelpCircle,
  FileText,
  ChevronDown,
  ChevronUp,
} from "lucide-react";
import { Button } from "@/shared/ui";
import { AppliedJobStatus, FormQuestionStatus } from "@/shared/api";

interface AppliedJobQuestionDto {
  id: string;
  questionText: string;
  answer?: string;
  status: FormQuestionStatus;
}

interface AppliedJobDetail {
  id: string;
  url: string;
  jobTitle?: string;
  company?: string;
  status: AppliedJobStatus;
  error?: string;
  jobDescription?: string;
  appliedAt: string;
  processId: string;
  configurationId: string;
  configurationName: string;
  questions: AppliedJobQuestionDto[];
}

export function AppliedJobDetailPage() {
  const navigate = useNavigate();
  const { appliedJobId } = useParams<{ appliedJobId: string }>();
  const [appliedJob, setAppliedJob] = useState<AppliedJobDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [cancelling, setCancelling] = useState(false);
  const [showDescription, setShowDescription] = useState(false);

  const fetchAppliedJob = async () => {
    if (!appliedJobId) return;
    setLoading(true);
    setError(null);

    try {
      const response = await fetch(`/api/applied-jobs/${appliedJobId}`);
      if (!response.ok) {
        if (response.status === 404) {
          setError("Aplicacion no encontrada");
        } else {
          setError("Error al cargar la aplicacion");
        }
        return;
      }
      const data = await response.json();
      setAppliedJob(data);
    } catch (err) {
      setError("Error al cargar la aplicacion");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchAppliedJob();
  }, [appliedJobId]);

  const handleCancel = async () => {
    if (!appliedJobId) return;
    if (!confirm("¿Estas seguro de que deseas cancelar esta aplicacion?")) return;

    setCancelling(true);
    try {
      const response = await fetch(`/api/applied-jobs/${appliedJobId}/cancel`, {
        method: "POST",
      });
      if (!response.ok) {
        throw new Error("Error al cancelar");
      }
      await fetchAppliedJob();
    } catch (err) {
      setError("Error al cancelar la aplicacion");
      console.error(err);
    } finally {
      setCancelling(false);
    }
  };

  const formatDate = (dateString: string | undefined) => {
    if (!dateString) return "-";
    const date = new Date(dateString);
    return new Intl.DateTimeFormat("es-AR", {
      dateStyle: "medium",
      timeStyle: "short",
    }).format(date);
  };

  const getStatusBadge = (status: AppliedJobStatus | undefined) => {
    switch (status) {
      case AppliedJobStatus.Applied:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-3 py-1 text-sm font-medium text-green-500">
            <CheckCircle className="h-4 w-4" />
            Aplicado
          </span>
        );
      case AppliedJobStatus.NeedsAnswers:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-orange-500/10 px-3 py-1 text-sm font-medium text-orange-500">
            <AlertTriangle className="h-4 w-4" />
            Necesita Respuestas
          </span>
        );
      case AppliedJobStatus.AlreadyApplied:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-blue-500/10 px-3 py-1 text-sm font-medium text-blue-500">
            <CheckCircle className="h-4 w-4" />
            Ya Aplicado
          </span>
        );
      case AppliedJobStatus.Error:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-red-500/10 px-3 py-1 text-sm font-medium text-red-500">
            <XCircle className="h-4 w-4" />
            Error
          </span>
        );
      case AppliedJobStatus.NotSupported:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-purple-500/10 px-3 py-1 text-sm font-medium text-purple-500">
            <Ban className="h-4 w-4" />
            No Soportado
          </span>
        );
      default:
        // Handle Cancelled status (value 5) - will be available after proxy regeneration
        if ((status as unknown as number) === 5) {
          return (
            <span className="inline-flex items-center gap-1 rounded-full bg-gray-500/10 px-3 py-1 text-sm font-medium text-gray-500">
              <XOctagon className="h-4 w-4" />
              Cancelado
            </span>
          );
        }
        return null;
    }
  };

  const getQuestionStatusBadge = (status: FormQuestionStatus | undefined) => {
    switch (status) {
      case FormQuestionStatus.Answered:
        return (
          <span className="inline-flex items-center rounded-full bg-green-500/10 px-2 py-0.5 text-xs font-medium text-green-500">
            Respondida
          </span>
        );
      case FormQuestionStatus.Pending:
        return (
          <span className="inline-flex items-center rounded-full bg-orange-500/10 px-2 py-0.5 text-xs font-medium text-orange-500">
            Pendiente
          </span>
        );
      case FormQuestionStatus.Skipped:
        return (
          <span className="inline-flex items-center rounded-full bg-yellow-500/10 px-2 py-0.5 text-xs font-medium text-yellow-500">
            Omitida
          </span>
        );
      default:
        return null;
    }
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center py-12">
        <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
      </div>
    );
  }

  if (error) {
    return (
      <div className="flex flex-col gap-6">
        <div className="flex items-center gap-4">
          <Button variant="ghost" size="icon" onClick={() => navigate(-1)}>
            <ArrowLeft className="h-4 w-4" />
          </Button>
          <h1 className="text-2xl font-bold">Detalle de Aplicacion</h1>
        </div>
        <div className="rounded-xl border border-destructive bg-destructive/10 p-6">
          <p className="text-destructive">{error}</p>
        </div>
      </div>
    );
  }

  if (!appliedJob) {
    return null;
  }

  const canCancel =
    appliedJob.status === AppliedJobStatus.NeedsAnswers ||
    appliedJob.status === AppliedJobStatus.Error;

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-4">
        <Button variant="ghost" size="icon" onClick={() => navigate(-1)}>
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
            <Briefcase className="h-5 w-5 text-primary" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">
              {appliedJob.jobTitle || "Sin titulo"}
            </h1>
            <p className="text-sm text-muted-foreground">
              {appliedJob.company || "Sin empresa"}
            </p>
          </div>
        </div>
        <div className="ml-auto flex items-center gap-4">
          {getStatusBadge(appliedJob.status)}
          {canCancel && (
            <Button
              variant="outline"
              onClick={handleCancel}
              disabled={cancelling}
              className="text-destructive hover:bg-destructive/10"
            >
              {cancelling ? (
                <Loader2 className="h-4 w-4 animate-spin mr-2" />
              ) : (
                <XOctagon className="h-4 w-4 mr-2" />
              )}
              Cancelar Aplicacion
            </Button>
          )}
          <Button
            variant="outline"
            onClick={() => window.open(appliedJob.url, "_blank")}
          >
            <ExternalLink className="h-4 w-4 mr-2" />
            Ver en sitio
          </Button>
        </div>
      </div>

      {/* Details Card */}
      <div className="rounded-xl border bg-card p-6">
        <h2 className="text-lg font-semibold mb-4">Detalles</h2>
        <div className="grid grid-cols-2 gap-4">
          <div>
            <p className="text-sm text-muted-foreground">Configuracion</p>
            <p className="font-medium">{appliedJob.configurationName}</p>
          </div>
          <div>
            <p className="text-sm text-muted-foreground">Fecha de aplicacion</p>
            <p className="font-medium">{formatDate(appliedJob.appliedAt)}</p>
          </div>
          <div>
            <p className="text-sm text-muted-foreground">URL</p>
            <a
              href={appliedJob.url}
              target="_blank"
              rel="noopener noreferrer"
              className="text-primary hover:underline break-all"
            >
              {appliedJob.url}
            </a>
          </div>
          {appliedJob.error && (
            <div className="col-span-2">
              <p className="text-sm text-muted-foreground">Error</p>
              <p className="text-destructive">{appliedJob.error}</p>
            </div>
          )}
        </div>
      </div>

      {/* Job Description Card */}
      {appliedJob.jobDescription && (
        <div className="rounded-xl border bg-card p-6">
          <button
            onClick={() => setShowDescription(!showDescription)}
            className="w-full flex items-center justify-between"
          >
            <div className="flex items-center gap-2">
              <FileText className="h-5 w-5 text-primary" />
              <h2 className="text-lg font-semibold">Descripcion del puesto</h2>
            </div>
            {showDescription ? (
              <ChevronUp className="h-5 w-5 text-muted-foreground" />
            ) : (
              <ChevronDown className="h-5 w-5 text-muted-foreground" />
            )}
          </button>
          {showDescription && (
            <div className="mt-4 prose prose-sm max-w-none text-muted-foreground whitespace-pre-wrap">
              {appliedJob.jobDescription}
            </div>
          )}
        </div>
      )}

      {/* Questions Card */}
      {appliedJob.questions && appliedJob.questions.length > 0 && (
        <div className="rounded-xl border bg-card p-6">
          <div className="flex items-center gap-2 mb-4">
            <HelpCircle className="h-5 w-5 text-primary" />
            <h2 className="text-lg font-semibold">
              Preguntas ({appliedJob.questions.length})
            </h2>
          </div>
          <div className="space-y-4">
            {appliedJob.questions.map((question) => (
              <div
                key={question.id}
                className="rounded-lg border p-4 hover:border-primary/30 transition-colors"
              >
                <div className="flex items-start justify-between gap-4">
                  <div className="flex-1">
                    <div className="flex items-center gap-2 mb-2">
                      <p className="font-medium">{question.questionText}</p>
                      {getQuestionStatusBadge(question.status)}
                    </div>
                    {question.answer ? (
                      <p className="text-sm text-muted-foreground">
                        <span className="text-foreground">Respuesta:</span>{" "}
                        {question.answer}
                      </p>
                    ) : (
                      <p className="text-sm text-muted-foreground italic">
                        Sin respuesta
                      </p>
                    )}
                  </div>
                  <Button
                    variant="outline"
                    size="sm"
                    onClick={() =>
                      navigate(
                        `/configurations/${appliedJob.configurationId}/questions`
                      )
                    }
                  >
                    Ver preguntas
                  </Button>
                </div>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
