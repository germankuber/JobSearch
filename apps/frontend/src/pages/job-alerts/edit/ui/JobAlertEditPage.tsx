import { useState, useEffect } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, Bell, Loader2 } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, UpdateJobAlertConfigurationRequest } from "@/shared/api";
import { JobAlertConfigForm, JobAlertFormData, defaultJobAlertFormData } from "@/pages/job-alerts/shared";

export function JobAlertEditPage() {
  const navigate = useNavigate();
  const { id } = useParams<{ id: string }>();
  const [loading, setLoading] = useState(false);
  const [loadingData, setLoadingData] = useState(true);
  const [initialData, setInitialData] = useState<JobAlertFormData>(defaultJobAlertFormData);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (id) {
      loadConfiguration(id);
    }
  }, [id]);

  const loadConfiguration = async (configId: string) => {
    try {
      const response = await apiClient.getJobAlertConfiguration(configId);
      setInitialData({
        name: response.name || "",
        description: response.description || "",
        providerIds: response.providerIds || [],
        includeKeywords: response.includeKeywords || [],
        excludeKeywords: response.excludeKeywords || [],
        aiFilteringPrompt: response.aiFilteringPrompt || "",
        scoreThreshold: response.scoreThreshold ?? 70,
        isActive: response.isActive ?? true,
        linkedInSearchUrl: response.linkedInSearchUrl || "",
        linkedInKeywords: response.linkedInKeywords || "",
        linkedInLocation: response.linkedInLocation || "",
      });
    } catch (err) {
      console.error("Error loading configuration:", err);
      setError("Error al cargar la configuracion");
    } finally {
      setLoadingData(false);
    }
  };

  const handleSubmit = async (formData: JobAlertFormData) => {
    if (!id) return;

    setLoading(true);

    try {
      const request = new UpdateJobAlertConfigurationRequest({
        name: formData.name,
        description: formData.description || undefined,
        providerIds: formData.providerIds,
        includeKeywords: formData.includeKeywords,
        excludeKeywords: formData.excludeKeywords,
        aiFilteringPrompt: formData.aiFilteringPrompt || undefined,
        scoreThreshold: formData.scoreThreshold,
        isActive: formData.isActive,
        linkedInSearchUrl: formData.linkedInSearchUrl.trim() || undefined,
        linkedInKeywords: formData.linkedInKeywords.trim() || undefined,
        linkedInLocation: formData.linkedInLocation.trim() || undefined,
      });

      await apiClient.updateJobAlertConfiguration(id, request);
      navigate("/job-alerts");
    } finally {
      setLoading(false);
    }
  };

  if (loadingData) {
    return (
      <div className="flex items-center justify-center h-64">
        <Loader2 className="h-8 w-8 animate-spin text-muted-foreground" />
      </div>
    );
  }

  if (error) {
    return (
      <div className="flex flex-col items-center justify-center h-64 gap-4">
        <p className="text-red-500">{error}</p>
        <Button onClick={() => navigate("/job-alerts")}>Volver</Button>
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center gap-4">
        <Button
          variant="ghost"
          size="icon"
          onClick={() => navigate("/job-alerts")}
        >
          <ArrowLeft className="h-4 w-4" />
        </Button>
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-yellow-500/20">
            <Bell className="h-5 w-5 text-yellow-500" />
          </div>
          <div>
            <h1 className="text-2xl font-bold">Editar Alerta de Trabajos</h1>
            <p className="text-sm text-muted-foreground">
              Modifica la configuracion de la alerta
            </p>
          </div>
        </div>
      </div>

      <JobAlertConfigForm
        initialData={initialData}
        onSubmit={handleSubmit}
        onCancel={() => navigate("/job-alerts")}
        submitLabel="Guardar Cambios"
        isSubmitting={loading}
      />
    </div>
  );
}
