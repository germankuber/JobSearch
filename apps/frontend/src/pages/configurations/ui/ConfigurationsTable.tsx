import { useNavigate } from "react-router-dom";
import { Loader2, Play, HelpCircle, Activity, Pencil, History } from "lucide-react";
import {
  Button,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/shared/ui";
import { ConfigurationDto } from "@/shared/api";

interface ConfigurationsTableProps {
  configurations: ConfigurationDto[];
  executingId: string | null;
  onExecute: (id: string) => void;
  showQuestionsColumn?: boolean;
  showApplicationsColumn?: boolean;
  showActionsHistoryButton?: boolean;
}

export function ConfigurationsTable({
  configurations,
  executingId,
  onExecute,
  showQuestionsColumn = true,
  showApplicationsColumn = true,
  showActionsHistoryButton = false,
}: ConfigurationsTableProps) {
  const navigate = useNavigate();

  const formatDate = (date: Date | undefined) => {
    if (!date) return "-";
    return new Intl.DateTimeFormat("es-AR", {
      dateStyle: "medium",
      timeStyle: "short",
    }).format(date);
  };

  const handleNavigateProcesses = (config: ConfigurationDto) => {
    let path = `/configurations/${config.id}/processes/linkedin`;
    if (config.providerName === "LinkedInFeed") {
      path = `/configurations/${config.id}/processes/linkedin-feed`;
    } else if (config.providerName === "RemoteYeah") {
      path = `/configurations/${config.id}/processes/remoteyeah`;
    }
    navigate(path);
  };

  return (
    <div className="rounded-xl border bg-card">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Nombre</TableHead>
            <TableHead>Descripcion</TableHead>
            <TableHead>Proveedor</TableHead>
            <TableHead className="text-center">Procesos</TableHead>
            {showApplicationsColumn && (
              <TableHead className="text-center">Aplicaciones</TableHead>
            )}
            {showQuestionsColumn && <TableHead>Preguntas</TableHead>}
            <TableHead>Creado</TableHead>
            <TableHead className="w-[200px] text-center">Acciones</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {configurations.map((config) => (
            <TableRow key={config.id}>
              <TableCell className="font-medium">{config.name}</TableCell>
              <TableCell className="text-muted-foreground">
                {config.description || "-"}
              </TableCell>
              <TableCell>
                <span className="inline-flex items-center rounded-full bg-primary/10 px-2.5 py-0.5 text-xs font-medium text-primary">
                  {config.providerName}
                </span>
              </TableCell>
              <TableCell className="text-center">
                <span className="font-medium">{config.processCount ?? 0}</span>
              </TableCell>
              {showApplicationsColumn && (
                <TableCell className="text-center">
                  <span className="font-medium">
                    {config.totalApplicationsCount ?? 0}
                  </span>
                </TableCell>
              )}
              {showQuestionsColumn && (
                <TableCell>
                  {(config.pendingQuestionsCount ?? 0) > 0 ? (
                    <span className="inline-flex items-center rounded-full bg-orange-500/10 px-2.5 py-0.5 text-xs font-medium text-orange-500">
                      {config.pendingQuestionsCount} pendientes
                    </span>
                  ) : (
                    <span className="text-muted-foreground">-</span>
                  )}
                </TableCell>
              )}
              <TableCell className="text-muted-foreground">
                {formatDate(config.createdAt)}
              </TableCell>
              <TableCell className="text-center">
                <div className="flex justify-center gap-1">
                  <Button
                    variant="ghost"
                    size="icon"
                    onClick={() =>
                      navigate(`/configurations/${config.id}/edit`)
                    }
                    title="Editar"
                  >
                    <Pencil className="h-4 w-4" />
                  </Button>
                  <Button
                    variant="ghost"
                    size="icon"
                    onClick={() => handleNavigateProcesses(config)}
                    title="Ver procesos"
                  >
                    <Activity className="h-4 w-4" />
                  </Button>
                  {showActionsHistoryButton && (
                    <Button
                      variant="ghost"
                      size="icon"
                      onClick={() =>
                        navigate(`/configurations/${config.id}/actions`)
                      }
                      title="Ver historial de acciones"
                    >
                      <History className="h-4 w-4" />
                    </Button>
                  )}
                  {showQuestionsColumn && (
                    <Button
                      variant="ghost"
                      size="icon"
                      onClick={() =>
                        navigate(`/configurations/${config.id}/questions`)
                      }
                      title="Ver preguntas"
                    >
                      <HelpCircle className="h-4 w-4" />
                    </Button>
                  )}
                  <Button
                    variant="ghost"
                    size="icon"
                    onClick={() => onExecute(config.id!)}
                    disabled={executingId === config.id}
                    title="Ejecutar"
                  >
                    {executingId === config.id ? (
                      <Loader2 className="h-4 w-4 animate-spin" />
                    ) : (
                      <Play className="h-4 w-4" />
                    )}
                  </Button>
                </div>
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  );
}
