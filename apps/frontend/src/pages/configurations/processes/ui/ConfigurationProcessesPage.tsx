import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, Loader2, Activity, CheckCircle, XCircle, Clock, AlertTriangle, ChevronLeft, ChevronRight } from "lucide-react";
import {
  Button,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  SimpleSelect,
} from "@/shared/ui";
import { apiClient, ProcessSummaryDto, JobApplicationProcessStatus } from "@/shared/api";

export function ConfigurationProcessesPage() {
  const navigate = useNavigate();
  const { configurationId } = useParams<{ configurationId: string }>();
  const [configurationName, setConfigurationName] = useState("");
  const [processes, setProcesses] = useState<ProcessSummaryDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Pagination
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(10);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);

  // Filters
  const [statusFilter, setStatusFilter] = useState<string>("all");

  const fetchProcesses = async () => {
    if (!configurationId) return;
    setLoading(true);
    try {
      const status = statusFilter && statusFilter !== "all"
        ? (statusFilter as JobApplicationProcessStatus)
        : undefined;
      const response = await apiClient.getProcessesByConfiguration(
        configurationId,
        status,
        pageNumber,
        pageSize
      );
      setConfigurationName(response.configurationName || "");
      setProcesses(response.processes || []);
      setTotalCount(response.pagination?.totalCount ?? 0);
      setTotalPages(response.pagination?.totalPages ?? 0);
    } catch (err) {
      setError("Error al cargar los procesos");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchProcesses();
  }, [configurationId, pageNumber, statusFilter]);

  const formatDate = (date: Date | undefined) => {
    if (!date) return "-";
    return new Intl.DateTimeFormat("es-AR", {
      dateStyle: "medium",
      timeStyle: "short",
    }).format(date);
  };

  const getStatusBadge = (status: JobApplicationProcessStatus | undefined) => {
    switch (status) {
      case JobApplicationProcessStatus.Completed:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-2.5 py-0.5 text-xs font-medium text-green-500">
            <CheckCircle className="h-3 w-3" />
            Completado
          </span>
        );
      case JobApplicationProcessStatus.Running:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-blue-500/10 px-2.5 py-0.5 text-xs font-medium text-blue-500">
            <Clock className="h-3 w-3 animate-spin" />
            Ejecutando
          </span>
        );
      case JobApplicationProcessStatus.Error:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-red-500/10 px-2.5 py-0.5 text-xs font-medium text-red-500">
            <XCircle className="h-3 w-3" />
            Error
          </span>
        );
      default:
        return null;
    }
  };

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
            <Activity className="h-5 w-5 text-primary" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Procesos de {configurationName}</h1>
            <p className="text-sm text-muted-foreground">
              Historial de ejecuciones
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

      {/* Status Filter */}
      <div className="flex items-center gap-4 rounded-xl border bg-card p-4">
        <div className="w-[200px]">
          <label className="text-sm font-medium text-foreground mb-1 block">
            Estado
          </label>
          <SimpleSelect
            options={[
              { value: "all", label: "Todos los estados" },
              { value: String(JobApplicationProcessStatus.Running), label: "Ejecutando" },
              { value: String(JobApplicationProcessStatus.Completed), label: "Completado" },
              { value: String(JobApplicationProcessStatus.Error), label: "Error" },
            ]}
            value={statusFilter}
            onChange={(value) => {
              setStatusFilter(value);
              setPageNumber(1);
            }}
            placeholder="Filtrar por estado"
          />
        </div>
        <div className="flex-1 text-right text-sm text-muted-foreground">
          {totalCount} procesos en total
        </div>
      </div>

      {!loading && !error && processes.length === 0 && (
        <div className="rounded-xl border bg-card p-6 text-center">
          <p className="text-muted-foreground">
            No hay procesos que coincidan con los filtros.
          </p>
        </div>
      )}

      {!loading && !error && processes.length > 0 && (
        <>
        <div className="rounded-xl border bg-card">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Estado</TableHead>
                <TableHead>Iniciado</TableHead>
                <TableHead>Finalizado</TableHead>
                <TableHead className="text-center">Total</TableHead>
                <TableHead className="text-center">Aplicados</TableHead>
                <TableHead className="text-center">Necesitan Respuestas</TableHead>
                <TableHead className="text-center">Preguntas Pendientes</TableHead>
                <TableHead>Acciones</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {processes.map((process) => (
                <TableRow key={process.id}>
                  <TableCell>{getStatusBadge(process.status)}</TableCell>
                  <TableCell className="text-muted-foreground">
                    {formatDate(process.startedAt)}
                  </TableCell>
                  <TableCell className="text-muted-foreground">
                    {formatDate(process.finishedAt)}
                  </TableCell>
                  <TableCell className="text-center font-medium">
                    {process.totalApplications}
                  </TableCell>
                  <TableCell className="text-center">
                    <span className="inline-flex items-center rounded-full bg-green-500/10 px-2 py-0.5 text-xs font-medium text-green-500">
                      {process.appliedCount}
                    </span>
                  </TableCell>
                  <TableCell className="text-center">
                    {(process.needsAnswersCount ?? 0) > 0 ? (
                      <span className="inline-flex items-center gap-1 rounded-full bg-orange-500/10 px-2 py-0.5 text-xs font-medium text-orange-500">
                        <AlertTriangle className="h-3 w-3" />
                        {process.needsAnswersCount}
                      </span>
                    ) : (
                      <span className="text-muted-foreground">0</span>
                    )}
                  </TableCell>
                  <TableCell className="text-center">
                    {(process.pendingQuestionsCount ?? 0) > 0 ? (
                      <span className="inline-flex items-center rounded-full bg-red-500/10 px-2 py-0.5 text-xs font-medium text-red-500">
                        {process.pendingQuestionsCount}
                      </span>
                    ) : (
                      <span className="text-muted-foreground">0</span>
                    )}
                  </TableCell>
                  <TableCell>
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => navigate(`/processes/${process.id}/applied-jobs`)}
                    >
                      Ver Aplicaciones
                    </Button>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>

        {/* Pagination */}
        {totalPages > 1 && (
          <div className="flex items-center justify-between">
            <p className="text-sm text-muted-foreground">
              Página {pageNumber} de {totalPages} ({totalCount} resultados)
            </p>
            <div className="flex gap-2">
              <Button
                variant="outline"
                size="sm"
                onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
                disabled={pageNumber === 1}
              >
                <ChevronLeft className="h-4 w-4" />
                Anterior
              </Button>
              <Button
                variant="outline"
                size="sm"
                onClick={() => setPageNumber((p) => Math.min(totalPages, p + 1))}
                disabled={pageNumber === totalPages}
              >
                Siguiente
                <ChevronRight className="h-4 w-4" />
              </Button>
            </div>
          </div>
        )}
      </>
      )}
    </div>
  );
}
