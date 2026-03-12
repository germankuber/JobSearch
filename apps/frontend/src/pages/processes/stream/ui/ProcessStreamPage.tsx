import { useNavigate, useParams } from "react-router-dom";
import {
  ArrowLeft,
  Loader2,
  CheckCircle,
  AlertTriangle,
  XCircle,
  ExternalLink,
  Wifi,
  WifiOff,
  Clock,
  BarChart3,
  Ban,
} from "lucide-react";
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
  useProcessStream,
  JobProcessingEventType,
  AppliedJobEvent,
} from "@/shared/hooks";

export function ProcessStreamPage() {
  const navigate = useNavigate();
  const { processId } = useParams<{ processId: string }>();

  const { appliedJobs, isConnected, isCompleted, error, stats, events } =
    useProcessStream(processId);

  const getLastEventMessage = () => {
    if (events.length === 0) return "Esperando eventos...";
    const lastEvent = events[events.length - 1];
    return lastEvent.message || getEventTypeMessage(lastEvent.type);
  };

  const getEventTypeMessage = (type: JobProcessingEventType) => {
    switch (type) {
      case JobProcessingEventType.ProcessStarted:
        return "Proceso iniciado";
      case JobProcessingEventType.JobApplied:
        return "Aplicado exitosamente";
      case JobProcessingEventType.JobNeedsAnswers:
        return "Necesita respuestas";
      case JobProcessingEventType.JobAlreadyApplied:
        return "Ya aplicado anteriormente";
      case JobProcessingEventType.JobSkipped:
        return "Omitido";
      case JobProcessingEventType.JobError:
        return "Error en el trabajo";
      case JobProcessingEventType.JobNotSupported:
        return "Plataforma no soportada";
      case JobProcessingEventType.PageChanged:
        return "Cambiando de pagina";
      case JobProcessingEventType.ProcessCompleted:
        return "Proceso completado";
      default:
        return "Procesando...";
    }
  };

  const getStatusBadge = (status: string) => {
    switch (status) {
      case "Applied":
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-2.5 py-0.5 text-xs font-medium text-green-500">
            <CheckCircle className="h-3 w-3" />
            Aplicado
          </span>
        );
      case "NeedsAnswers":
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-orange-500/10 px-2.5 py-0.5 text-xs font-medium text-orange-500">
            <AlertTriangle className="h-3 w-3" />
            Necesita Respuestas
          </span>
        );
      case "AlreadyApplied":
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-blue-500/10 px-2.5 py-0.5 text-xs font-medium text-blue-500">
            <CheckCircle className="h-3 w-3" />
            Ya Aplicado
          </span>
        );
      case "Error":
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-red-500/10 px-2.5 py-0.5 text-xs font-medium text-red-500">
            <XCircle className="h-3 w-3" />
            Error
          </span>
        );
      case "NotSupported":
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-purple-500/10 px-2.5 py-0.5 text-xs font-medium text-purple-500">
            <Ban className="h-3 w-3" />
            No Soportado
          </span>
        );
      default:
        return null;
    }
  };

  const formatDate = (date: string | undefined) => {
    if (!date) return "-";
    return new Intl.DateTimeFormat("es-AR", {
      dateStyle: "medium",
      timeStyle: "short",
    }).format(new Date(date));
  };

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-4">
        <Button variant="ghost" size="icon" onClick={() => navigate(-1)}>
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
            <BarChart3 className="h-5 w-5 text-primary" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Proceso en Vivo</h1>
            <p className="text-sm text-muted-foreground">
              {getLastEventMessage()}
            </p>
          </div>
        </div>
        <div className="ml-auto flex items-center gap-2">
          {isConnected ? (
            <span className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-3 py-1 text-sm font-medium text-green-500">
              <Wifi className="h-4 w-4" />
              Conectado
            </span>
          ) : isCompleted ? (
            <span className="inline-flex items-center gap-1 rounded-full bg-blue-500/10 px-3 py-1 text-sm font-medium text-blue-500">
              <CheckCircle className="h-4 w-4" />
              Completado
            </span>
          ) : (
            <span className="inline-flex items-center gap-1 rounded-full bg-orange-500/10 px-3 py-1 text-sm font-medium text-orange-500">
              <WifiOff className="h-4 w-4" />
              Desconectado
            </span>
          )}
        </div>
      </div>

      {/* Stats Cards */}
      <div className="grid grid-cols-2 md:grid-cols-6 gap-4">
        <div className="rounded-xl border bg-card p-4">
          <div className="flex items-center gap-2 text-muted-foreground mb-1">
            <Clock className="h-4 w-4" />
            <span className="text-sm">Procesados</span>
          </div>
          <p className="text-2xl font-bold">{stats.totalProcessed}</p>
        </div>
        <div className="rounded-xl border bg-card p-4">
          <div className="flex items-center gap-2 text-green-500 mb-1">
            <CheckCircle className="h-4 w-4" />
            <span className="text-sm">Aplicados</span>
          </div>
          <p className="text-2xl font-bold text-green-500">
            {stats.appliedCount}
          </p>
        </div>
        <div className="rounded-xl border bg-card p-4">
          <div className="flex items-center gap-2 text-orange-500 mb-1">
            <AlertTriangle className="h-4 w-4" />
            <span className="text-sm">Necesitan Respuestas</span>
          </div>
          <p className="text-2xl font-bold text-orange-500">
            {stats.needsAnswersCount}
          </p>
        </div>
        <div className="rounded-xl border bg-card p-4">
          <div className="flex items-center gap-2 text-purple-500 mb-1">
            <Ban className="h-4 w-4" />
            <span className="text-sm">No Soportados</span>
          </div>
          <p className="text-2xl font-bold text-purple-500">
            {stats.notSupportedCount}
          </p>
        </div>
        <div className="rounded-xl border bg-card p-4">
          <div className="flex items-center gap-2 text-muted-foreground mb-1">
            <XCircle className="h-4 w-4" />
            <span className="text-sm">Omitidos</span>
          </div>
          <p className="text-2xl font-bold">{stats.skippedCount}</p>
        </div>
        <div className="rounded-xl border bg-card p-4">
          <div className="flex items-center gap-2 text-muted-foreground mb-1">
            <BarChart3 className="h-4 w-4" />
            <span className="text-sm">Pagina</span>
          </div>
          <p className="text-2xl font-bold">{stats.currentPage}</p>
        </div>
      </div>

      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-6">
          <p className="text-destructive">{error}</p>
        </div>
      )}

      {/* Loading state when no jobs yet */}
      {!isCompleted && appliedJobs.length === 0 && (
        <div className="flex flex-col items-center justify-center py-12 gap-4">
          <Loader2 className="h-8 w-8 animate-spin text-primary" />
          <p className="text-muted-foreground">
            Esperando trabajos procesados...
          </p>
        </div>
      )}

      {/* Jobs Table */}
      {appliedJobs.length > 0 && (
        <div className="rounded-xl border bg-card">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Puesto</TableHead>
                <TableHead>Empresa</TableHead>
                <TableHead>Estado</TableHead>
                <TableHead>Fecha</TableHead>
                <TableHead>Acciones</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {[...appliedJobs].reverse().map((job: AppliedJobEvent) => (
                <TableRow key={job.id} className="animate-in fade-in duration-300">
                  <TableCell className="font-medium">
                    {job.jobTitle || "Sin titulo"}
                  </TableCell>
                  <TableCell className="text-muted-foreground">
                    {job.company || "Sin empresa"}
                  </TableCell>
                  <TableCell>{getStatusBadge(job.status)}</TableCell>
                  <TableCell className="text-muted-foreground">
                    {formatDate(job.appliedAt)}
                  </TableCell>
                  <TableCell>
                    <Button
                      variant="ghost"
                      size="icon"
                      onClick={() => window.open(job.url, "_blank")}
                      title="Abrir en LinkedIn"
                    >
                      <ExternalLink className="h-4 w-4" />
                    </Button>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}

      {/* Completed state */}
      {isCompleted && appliedJobs.length === 0 && (
        <div className="rounded-xl border bg-card p-6 text-center">
          <CheckCircle className="h-12 w-12 text-green-500 mx-auto mb-4" />
          <p className="text-lg font-medium">Proceso completado</p>
          <p className="text-muted-foreground">
            No se procesaron nuevos trabajos en esta ejecucion.
          </p>
        </div>
      )}
    </div>
  );
}
