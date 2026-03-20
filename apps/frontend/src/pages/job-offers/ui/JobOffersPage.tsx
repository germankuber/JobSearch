import { useEffect, useState } from "react";
import { useSearchParams } from "react-router-dom";
import {
  Loader2,
  Briefcase,
  CheckCircle,
  XCircle,
  Clock,
  AlertTriangle,
  ExternalLink,
  ChevronLeft,
  ChevronRight,
  Search,
  Percent,
} from "lucide-react";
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
import { apiClient, JobOfferDto, JobOfferStatus, JobAlertConfigurationDto } from "@/shared/api";

export function JobOffersPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const [jobOffers, setJobOffers] = useState<JobOfferDto[]>([]);
  const [configurations, setConfigurations] = useState<JobAlertConfigurationDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Pagination
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(20);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);

  // Filters from URL params
  const configurationIdParam = searchParams.get("configurationId");
  const [statusFilter, setStatusFilter] = useState<string>(searchParams.get("status") || "all");
  const [configurationFilter, setConfigurationFilter] = useState<string>(configurationIdParam || "all");
  const [minScoreFilter, setMinScoreFilter] = useState<string>(searchParams.get("minScore") || "");
  const [maxScoreFilter, setMaxScoreFilter] = useState<string>(searchParams.get("maxScore") || "");

  const fetchConfigurations = async () => {
    try {
      const response = await apiClient.getAllJobAlertConfigurations();
      setConfigurations(response.configurations || []);
    } catch (err) {
      console.error("Error loading configurations:", err);
    }
  };

  const fetchJobOffers = async () => {
    setLoading(true);
    try {
      const status = statusFilter && statusFilter !== "all"
        ? (statusFilter as JobOfferStatus)
        : undefined;
      const configId = configurationFilter && configurationFilter !== "all"
        ? configurationFilter
        : undefined;
      const minScore = minScoreFilter ? parseInt(minScoreFilter) : undefined;
      const maxScore = maxScoreFilter ? parseInt(maxScoreFilter) : undefined;

      const response = await apiClient.getAllJobOffers(
        pageNumber,
        pageSize,
        configId,
        status,
        minScore,
        maxScore
      );
      setJobOffers(response.jobOffers || []);
      setTotalCount(response.totalCount ?? 0);
      setTotalPages(response.totalPages ?? 0);
    } catch (err) {
      setError("Error al cargar las ofertas de trabajo");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchConfigurations();
  }, []);

  useEffect(() => {
    fetchJobOffers();
  }, [pageNumber, statusFilter, configurationFilter]);

  const handleSearch = () => {
    setPageNumber(1);
    updateUrlParams();
    fetchJobOffers();
  };

  const updateUrlParams = () => {
    const params = new URLSearchParams();
    if (configurationFilter && configurationFilter !== "all") {
      params.set("configurationId", configurationFilter);
    }
    if (statusFilter && statusFilter !== "all") {
      params.set("status", statusFilter);
    }
    if (minScoreFilter) {
      params.set("minScore", minScoreFilter);
    }
    if (maxScoreFilter) {
      params.set("maxScore", maxScoreFilter);
    }
    setSearchParams(params);
  };

  const formatDate = (date: Date | undefined) => {
    if (!date) return "-";
    return new Intl.DateTimeFormat("es-AR", {
      dateStyle: "medium",
      timeStyle: "short",
    }).format(new Date(date));
  };

  const getStatusBadge = (status: JobOfferStatus | undefined) => {
    switch (status) {
      case JobOfferStatus.Pending:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-gray-500/10 px-2.5 py-0.5 text-xs font-medium text-gray-500">
            <Clock className="h-3 w-3" />
            Pendiente
          </span>
        );
      case JobOfferStatus.Processing:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-blue-500/10 px-2.5 py-0.5 text-xs font-medium text-blue-500">
            <Loader2 className="h-3 w-3 animate-spin" />
            Procesando
          </span>
        );
      case JobOfferStatus.Matched:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-2.5 py-0.5 text-xs font-medium text-green-500">
            <CheckCircle className="h-3 w-3" />
            Coincide
          </span>
        );
      case JobOfferStatus.Rejected:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-red-500/10 px-2.5 py-0.5 text-xs font-medium text-red-500">
            <XCircle className="h-3 w-3" />
            Rechazado
          </span>
        );
      case JobOfferStatus.Failed:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-orange-500/10 px-2.5 py-0.5 text-xs font-medium text-orange-500">
            <AlertTriangle className="h-3 w-3" />
            Error
          </span>
        );
      default:
        return null;
    }
  };

  const getScoreBadge = (score: number | undefined) => {
    if (score === undefined || score === null) return "-";

    let colorClass = "bg-gray-500/10 text-gray-500";
    if (score >= 80) {
      colorClass = "bg-green-500/10 text-green-500";
    } else if (score >= 60) {
      colorClass = "bg-yellow-500/10 text-yellow-500";
    } else if (score >= 40) {
      colorClass = "bg-orange-500/10 text-orange-500";
    } else {
      colorClass = "bg-red-500/10 text-red-500";
    }

    return (
      <span className={`inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-xs font-medium ${colorClass}`}>
        <Percent className="h-3 w-3" />
        {score}%
      </span>
    );
  };

  const statusOptions = [
    { value: "all", label: "Todos los estados" },
    { value: JobOfferStatus.Pending, label: "Pendiente" },
    { value: JobOfferStatus.Processing, label: "Procesando" },
    { value: JobOfferStatus.Matched, label: "Coincide" },
    { value: JobOfferStatus.Rejected, label: "Rechazado" },
    { value: JobOfferStatus.Failed, label: "Error" },
  ];

  const configurationOptions = [
    { value: "all", label: "Todas las configuraciones" },
    ...configurations.map((c) => ({
      value: c.id || "",
      label: c.name || "Sin nombre",
    })),
  ];

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-blue-500/20">
            <Briefcase className="h-5 w-5 text-blue-500" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Ofertas de Trabajo</h1>
            <p className="text-sm text-muted-foreground">
              {totalCount} ofertas en total
            </p>
          </div>
        </div>
      </div>

      {/* Filters */}
      <div className="flex flex-wrap gap-4 rounded-xl border bg-card p-4">
        <div className="w-[250px]">
          <label className="text-sm font-medium text-foreground mb-1 block">
            Configuracion
          </label>
          <SimpleSelect
            options={configurationOptions}
            value={configurationFilter}
            onChange={(value) => {
              setConfigurationFilter(value);
              setPageNumber(1);
            }}
            placeholder="Filtrar por configuracion"
          />
        </div>
        <div className="w-[180px]">
          <label className="text-sm font-medium text-foreground mb-1 block">
            Estado
          </label>
          <SimpleSelect
            options={statusOptions}
            value={statusFilter}
            onChange={(value) => {
              setStatusFilter(value);
              setPageNumber(1);
            }}
            placeholder="Filtrar por estado"
          />
        </div>
        <div className="w-[120px]">
          <label className="text-sm font-medium text-foreground mb-1 block">
            Score Min
          </label>
          <input
            type="number"
            min="0"
            max="100"
            value={minScoreFilter}
            onChange={(e) => setMinScoreFilter(e.target.value)}
            onKeyDown={(e) => e.key === "Enter" && handleSearch()}
            placeholder="0"
            className="w-full rounded-lg border border-border bg-input px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30"
          />
        </div>
        <div className="w-[120px]">
          <label className="text-sm font-medium text-foreground mb-1 block">
            Score Max
          </label>
          <input
            type="number"
            min="0"
            max="100"
            value={maxScoreFilter}
            onChange={(e) => setMaxScoreFilter(e.target.value)}
            onKeyDown={(e) => e.key === "Enter" && handleSearch()}
            placeholder="100"
            className="w-full rounded-lg border border-border bg-input px-3 py-2 text-sm text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30"
          />
        </div>
        <div className="flex items-end">
          <Button onClick={handleSearch}>
            <Search className="h-4 w-4 mr-2" />
            Buscar
          </Button>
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

      {!loading && !error && jobOffers.length === 0 && (
        <div className="rounded-xl border bg-card p-6 text-center">
          <p className="text-muted-foreground">
            No hay ofertas que coincidan con los filtros.
          </p>
        </div>
      )}

      {!loading && !error && jobOffers.length > 0 && (
        <>
          <div className="rounded-xl border bg-card">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead className="w-[300px]">Titulo</TableHead>
                  <TableHead>Configuracion</TableHead>
                  <TableHead>Provider</TableHead>
                  <TableHead>Estado</TableHead>
                  <TableHead>Score</TableHead>
                  <TableHead>Fecha</TableHead>
                  <TableHead>Acciones</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {jobOffers.map((offer) => (
                  <TableRow key={offer.id}>
                    <TableCell className="font-medium">
                      <div className="max-w-[300px] truncate" title={offer.title || ""}>
                        {offer.title || "Sin titulo"}
                      </div>
                    </TableCell>
                    <TableCell className="text-muted-foreground">
                      {offer.configurationName || "-"}
                    </TableCell>
                    <TableCell>
                      <span className="inline-flex items-center rounded-full bg-purple-500/10 px-2 py-0.5 text-xs text-purple-500">
                        {offer.providerName || "-"}
                      </span>
                    </TableCell>
                    <TableCell>{getStatusBadge(offer.status)}</TableCell>
                    <TableCell>{getScoreBadge(offer.scorePercentage)}</TableCell>
                    <TableCell className="text-muted-foreground text-sm">
                      {formatDate(offer.fetchedAt)}
                    </TableCell>
                    <TableCell>
                      <div className="flex gap-1">
                        <Button
                          variant="ghost"
                          size="icon"
                          onClick={() => window.open(offer.url, "_blank")}
                          title="Ver oferta"
                        >
                          <ExternalLink className="h-4 w-4" />
                        </Button>
                      </div>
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
                Pagina {pageNumber} de {totalPages} ({totalCount} resultados)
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
