import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { ArrowLeft, Bell } from "lucide-react";
import { Button } from "@/shared/ui";
import { apiClient, CreateJobAlertConfigurationCommand } from "@/shared/api";
import { JobAlertConfigForm, JobAlertFormData } from "@/pages/job-alerts/shared";

export function JobAlertsConfigPage() {
  const navigate = useNavigate();
  const [loading, setLoading] = useState(false);

  const handleSubmit = async (formData: JobAlertFormData) => {
    setLoading(true);

    try {
      const command = new CreateJobAlertConfigurationCommand({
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

      await apiClient.createJobAlertConfiguration(command);
      navigate("/job-alerts");
    } finally {
      setLoading(false);
    }
  };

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
            <h1 className="text-2xl font-bold">Nueva Alerta de Trabajos</h1>
            <p className="text-sm text-muted-foreground">
              Configura alertas automaticas para ofertas de trabajo
            </p>
          </div>
        </div>
      </div>

      <JobAlertConfigForm
        onSubmit={handleSubmit}
        onCancel={() => navigate("/job-alerts")}
        submitLabel="Crear Alerta"
        isSubmitting={loading}
      />
    </div>
  );
}
