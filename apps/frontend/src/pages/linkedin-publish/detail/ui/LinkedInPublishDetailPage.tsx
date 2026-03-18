import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import {
  ArrowLeft,
  Loader2,
  Send,
  Plus,
  Clock,
  Link2,
  CheckCircle,
  Circle,
  Pencil,
  Trash2,
  ExternalLink,
  Sparkles,
  X,
  Play,
  GripVertical,
} from "lucide-react";
import { Reorder } from "framer-motion";
import { Button, ConfirmDialog } from "@/shared/ui";
import {
  apiClient,
  GetLinkedInPublishConfigurationResponse,
  LinkedInPublishLinkDto,
  CreateLinkedInPublishLinkCommand,
  TestGenerateLinkedInPublishContentCommand,
  ReorderLinkedInPublishLinksCommand,
} from "@/shared/api";

export function LinkedInPublishDetailPage() {
  const navigate = useNavigate();
  const { id } = useParams<{ id: string }>();
  const [loading, setLoading] = useState(true);
  const [configuration, setConfiguration] = useState<GetLinkedInPublishConfigurationResponse | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Add link form state
  const [showAddLink, setShowAddLink] = useState(false);
  const [newLinkUrl, setNewLinkUrl] = useState("");
  const [newLinkTitle, setNewLinkTitle] = useState("");
  const [addingLink, setAddingLink] = useState(false);
  const [deletingLinkId, setDeletingLinkId] = useState<string | null>(null);
  const [publishingLinkId, setPublishingLinkId] = useState<string | null>(null);

  // Test generation modal state
  const [showTestModal, setShowTestModal] = useState(false);
  const [testUrl, setTestUrl] = useState("");
  const [testGenerating, setTestGenerating] = useState(false);
  const [testResult, setTestResult] = useState<string | null>(null);

  // Confirmation dialogs state
  const [confirmDeleteOpen, setConfirmDeleteOpen] = useState(false);
  const [confirmPublishOpen, setConfirmPublishOpen] = useState(false);
  const [selectedLinkId, setSelectedLinkId] = useState<string | null>(null);

  const fetchConfiguration = async () => {
    if (!id) return;
    try {
      const response = await apiClient.getLinkedInPublishConfiguration(id);
      setConfiguration(response);
    } catch (err) {
      setError("Error al cargar la configuración");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchConfiguration();
  }, [id]);

  const handleAddLink = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!id || !newLinkUrl.trim()) return;

    setAddingLink(true);
    setError(null);

    try {
      const command = new CreateLinkedInPublishLinkCommand({
        configurationId: id,
        url: newLinkUrl.trim(),
        title: newLinkTitle.trim() || undefined,
      });
      await apiClient.createLinkedInPublishLink(id, command);
      await fetchConfiguration();
      setNewLinkUrl("");
      setNewLinkTitle("");
      setShowAddLink(false);
    } catch (err) {
      setError("Error al agregar el link");
      console.error(err);
    } finally {
      setAddingLink(false);
    }
  };

  const openDeleteConfirm = (linkId: string) => {
    setSelectedLinkId(linkId);
    setConfirmDeleteOpen(true);
  };

  const handleDeleteLink = async () => {
    if (!id || !selectedLinkId) return;

    setDeletingLinkId(selectedLinkId);
    setConfirmDeleteOpen(false);
    try {
      await apiClient.deleteLinkedInPublishLink(id, selectedLinkId);
      await fetchConfiguration();
    } catch (err) {
      setError("Error al eliminar el link");
      console.error(err);
    } finally {
      setDeletingLinkId(null);
      setSelectedLinkId(null);
    }
  };

  const openPublishConfirm = (linkId: string) => {
    setSelectedLinkId(linkId);
    setConfirmPublishOpen(true);
  };

  const handlePublishNow = async () => {
    if (!id || !selectedLinkId) return;

    setPublishingLinkId(selectedLinkId);
    setConfirmPublishOpen(false);
    setError(null);
    try {
      await apiClient.publishNowLinkedInPublishLink(id, selectedLinkId);
      await fetchConfiguration();
    } catch (err) {
      setError("Error al publicar el link");
      console.error(err);
    } finally {
      setPublishingLinkId(null);
      setSelectedLinkId(null);
    }
  };

  const handleTestGenerate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!id || !testUrl.trim()) return;

    setTestGenerating(true);
    setTestResult(null);
    setError(null);

    try {
      const command = new TestGenerateLinkedInPublishContentCommand({
        configurationId: id,
        url: testUrl.trim(),
      });
      const response = await apiClient.testGenerateLinkedInPublishContent(id, command);
      setTestResult(response.generatedContent || "");
    } catch (err) {
      setError("Error al generar el contenido de prueba");
      console.error(err);
    } finally {
      setTestGenerating(false);
    }
  };

  const formatTime = (time: string) => {
    const parts = time.split(":");
    return `${parts[0]}:${parts[1]}`;
  };

  const formatDate = (date: Date | string) => {
    const dateObj = typeof date === "string" ? new Date(date) : date;
    return dateObj.toLocaleDateString("es-ES", {
      day: "2-digit",
      month: "short",
      year: "numeric",
      hour: "2-digit",
      minute: "2-digit",
    });
  };

  if (loading) {
    return (
      <div className="flex items-center justify-center py-12">
        <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
      </div>
    );
  }

  if (!configuration) {
    return (
      <div className="rounded-xl border border-destructive bg-destructive/10 p-6">
        <p className="text-destructive">Configuración no encontrada</p>
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-6">
      {/* Header */}
      <div className="flex items-center justify-between">
        <div className="flex items-center gap-4">
          <Button variant="ghost" size="icon" onClick={() => navigate("/linkedin-publish")}>
            <ArrowLeft className="h-4 w-4" />
          </Button>
          <div className="flex items-center gap-3">
            <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-blue-500/20">
              <Send className="h-5 w-5 text-blue-500" />
            </div>
            <div>
              <div className="flex items-center gap-2">
                <h1 className="text-2xl font-bold">{configuration.name}</h1>
                {configuration.isActive ? (
                  <span className="inline-flex items-center gap-1 rounded-full bg-green-500/20 px-2 py-0.5 text-xs text-green-600">
                    <CheckCircle className="h-3 w-3" />
                    Activo
                  </span>
                ) : (
                  <span className="inline-flex items-center gap-1 rounded-full bg-gray-500/20 px-2 py-0.5 text-xs text-gray-600">
                    <Circle className="h-3 w-3" />
                    Inactivo
                  </span>
                )}
              </div>
              <div className="flex items-center gap-2 text-sm text-muted-foreground">
                <Clock className="h-4 w-4" />
                <span>Publica a las {formatTime(configuration.publishTime || "00:00:00")}</span>
              </div>
            </div>
          </div>
        </div>
        <div className="flex items-center gap-2">
          <Button variant="outline" onClick={() => setShowTestModal(true)}>
            <Sparkles className="h-4 w-4 mr-2" />
            Probar Generación
          </Button>
          <Button variant="outline" onClick={() => navigate(`/linkedin-publish/${id}/edit`)}>
            <Pencil className="h-4 w-4 mr-2" />
            Editar
          </Button>
        </div>
      </div>

      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-4">
          <p className="text-destructive">{error}</p>
        </div>
      )}

      {/* Configuration Details */}
      <div className="rounded-xl border bg-card p-6">
        <h2 className="text-lg font-semibold mb-4">Instrucciones para AI</h2>
        <p className="text-sm text-muted-foreground whitespace-pre-wrap">
          {configuration.instructions}
        </p>
        {configuration.comments && (
          <>
            <h3 className="text-md font-medium mt-4 mb-2">Comentarios</h3>
            <p className="text-sm text-muted-foreground">{configuration.comments}</p>
          </>
        )}
      </div>

      {/* Links Section */}
      <div className="rounded-xl border bg-card p-6">
        <div className="flex items-center justify-between mb-4">
          <h2 className="text-lg font-semibold flex items-center gap-2">
            <Link2 className="h-5 w-5" />
            Links para Publicar
          </h2>
          <Button size="sm" onClick={() => setShowAddLink(true)}>
            <Plus className="h-4 w-4 mr-2" />
            Agregar Link
          </Button>
        </div>

        {/* Add Link Form */}
        {showAddLink && (
          <form onSubmit={handleAddLink} className="mb-4 p-4 rounded-lg border bg-muted/50">
            <div className="grid gap-4">
              <div className="space-y-2">
                <label htmlFor="newLinkUrl" className="text-sm font-medium">
                  URL *
                </label>
                <input
                  id="newLinkUrl"
                  type="url"
                  required
                  value={newLinkUrl}
                  onChange={(e) => setNewLinkUrl(e.target.value)}
                  className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                  placeholder="https://ejemplo.com/articulo"
                />
              </div>
              <div className="space-y-2">
                <label htmlFor="newLinkTitle" className="text-sm font-medium">
                  Título (opcional)
                </label>
                <input
                  id="newLinkTitle"
                  type="text"
                  value={newLinkTitle}
                  onChange={(e) => setNewLinkTitle(e.target.value)}
                  className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                  placeholder="Descripción del artículo"
                />
              </div>
              <div className="flex justify-end gap-2">
                <Button
                  type="button"
                  variant="ghost"
                  size="sm"
                  onClick={() => {
                    setShowAddLink(false);
                    setNewLinkUrl("");
                    setNewLinkTitle("");
                  }}
                  disabled={addingLink}
                >
                  Cancelar
                </Button>
                <Button type="submit" size="sm" disabled={addingLink}>
                  {addingLink && <Loader2 className="h-4 w-4 mr-2 animate-spin" />}
                  Agregar
                </Button>
              </div>
            </div>
          </form>
        )}

        {/* Links List */}
        {(!configuration.links || configuration.links.length === 0) && !showAddLink && (
          <p className="text-sm text-muted-foreground text-center py-8">
            No hay links agregados todavía. Agrega un link para programar una publicación.
          </p>
        )}

        {configuration.links && configuration.links.length > 0 && (
          <div className="space-y-3">
            {configuration.links.map((link: LinkedInPublishLinkDto) => (
              <div
                key={link.id}
                className={`rounded-lg border p-4 ${
                  link.isPublished ? "bg-green-500/5 border-green-500/20" : "bg-muted/30"
                }`}
              >
                <div className="flex items-start justify-between">
                  <div className="flex-1 min-w-0">
                    <div className="flex items-center gap-2">
                      {link.isPublished ? (
                        <CheckCircle className="h-4 w-4 text-green-500 shrink-0" />
                      ) : (
                        <Circle className="h-4 w-4 text-muted-foreground shrink-0" />
                      )}
                      <span className="font-medium truncate">
                        {link.title || link.url}
                      </span>
                    </div>
                    <a
                      href={link.url}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="text-sm text-blue-500 hover:underline flex items-center gap-1 mt-1"
                    >
                      {link.url}
                      <ExternalLink className="h-3 w-3" />
                    </a>
                    {link.isPublished && link.publishedAt && (
                      <p className="text-xs text-muted-foreground mt-2">
                        Publicado: {formatDate(link.publishedAt)}
                      </p>
                    )}
                    {link.isPublished && link.linkedInPostUrl && (
                      <a
                        href={link.linkedInPostUrl}
                        target="_blank"
                        rel="noopener noreferrer"
                        className="text-xs text-blue-500 hover:underline flex items-center gap-1 mt-1"
                      >
                        Ver publicación en LinkedIn
                        <ExternalLink className="h-3 w-3" />
                      </a>
                    )}
                    {link.isPublished && link.publishedContent && (
                      <details className="mt-2">
                        <summary className="text-xs text-muted-foreground cursor-pointer hover:text-foreground">
                          Ver contenido publicado
                        </summary>
                        <p className="mt-2 text-sm text-muted-foreground whitespace-pre-wrap p-3 rounded bg-muted">
                          {link.publishedContent}
                        </p>
                      </details>
                    )}
                  </div>
                  {!link.isPublished && (
                    <div className="flex items-center gap-1">
                      <Button
                        variant="ghost"
                        size="icon"
                        disabled={publishingLinkId === link.id || deletingLinkId === link.id}
                        onClick={() => openPublishConfirm(link.id!)}
                        title="Publicar ahora"
                      >
                        {publishingLinkId === link.id ? (
                          <Loader2 className="h-4 w-4 animate-spin" />
                        ) : (
                          <Play className="h-4 w-4 text-green-500" />
                        )}
                      </Button>
                      <Button
                        variant="ghost"
                        size="icon"
                        disabled={deletingLinkId === link.id || publishingLinkId === link.id}
                        onClick={() => openDeleteConfirm(link.id!)}
                        title="Eliminar"
                      >
                        {deletingLinkId === link.id ? (
                          <Loader2 className="h-4 w-4 animate-spin" />
                        ) : (
                          <Trash2 className="h-4 w-4 text-destructive" />
                        )}
                      </Button>
                    </div>
                  )}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {/* Confirm Delete Dialog */}
      <ConfirmDialog
        open={confirmDeleteOpen}
        onOpenChange={setConfirmDeleteOpen}
        title="Eliminar Link"
        description="¿Estás seguro de que quieres eliminar este link? Esta acción no se puede deshacer."
        confirmLabel="Eliminar"
        cancelLabel="Cancelar"
        variant="danger"
        onConfirm={handleDeleteLink}
        loading={deletingLinkId !== null}
      />

      {/* Confirm Publish Dialog */}
      <ConfirmDialog
        open={confirmPublishOpen}
        onOpenChange={setConfirmPublishOpen}
        title="Publicar en LinkedIn"
        description="Se generará el contenido con AI y se publicará en LinkedIn. Este proceso puede tomar unos segundos."
        confirmLabel="Publicar"
        cancelLabel="Cancelar"
        variant="success"
        onConfirm={handlePublishNow}
        loading={publishingLinkId !== null}
      />

      {/* Test Generation Modal */}
      {showTestModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50">
          <div className="w-full max-w-2xl mx-4 rounded-xl border bg-card p-6 shadow-lg max-h-[90vh] overflow-y-auto">
            <div className="flex items-center justify-between mb-4">
              <h2 className="text-lg font-semibold flex items-center gap-2">
                <Sparkles className="h-5 w-5 text-blue-500" />
                Probar Generación de Contenido
              </h2>
              <Button variant="ghost" size="icon" onClick={() => {
                setShowTestModal(false);
                setTestUrl("");
                setTestResult(null);
              }}>
                <X className="h-4 w-4" />
              </Button>
            </div>

            <form onSubmit={handleTestGenerate}>
              <div className="space-y-2 mb-4">
                <label htmlFor="testUrl" className="text-sm font-medium">
                  URL de prueba
                </label>
                <input
                  id="testUrl"
                  type="url"
                  required
                  value={testUrl}
                  onChange={(e) => setTestUrl(e.target.value)}
                  className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                  placeholder="https://ejemplo.com/articulo"
                />
                <p className="text-xs text-muted-foreground">
                  Ingresa una URL para generar contenido de prueba usando las instrucciones de esta configuración.
                </p>
              </div>

              <Button type="submit" disabled={testGenerating} className="w-full">
                {testGenerating && <Loader2 className="h-4 w-4 mr-2 animate-spin" />}
                {testGenerating ? "Generando..." : "Generar Contenido"}
              </Button>
            </form>

            {testResult && (
              <div className="mt-4 p-4 rounded-lg border bg-muted">
                <h3 className="text-sm font-medium mb-2">Contenido Generado:</h3>
                <p className="text-sm whitespace-pre-wrap">{testResult}</p>
              </div>
            )}
          </div>
        </div>
      )}
    </div>
  );
}
