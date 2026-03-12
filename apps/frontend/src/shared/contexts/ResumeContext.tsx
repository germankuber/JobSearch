import { createContext, useContext, useState, useEffect, ReactNode, useCallback } from "react";
import { apiClient } from "@/shared/api";

interface ResumeContextType {
  hasResume: boolean;
  isLoading: boolean;
  error: string | null;
  refetch: () => Promise<void>;
}

const ResumeContext = createContext<ResumeContextType | null>(null);

export function useResume() {
  const context = useContext(ResumeContext);
  if (!context) {
    throw new Error("useResume must be used within a ResumeProvider");
  }
  return context;
}

interface ResumeProviderProps {
  children: ReactNode;
}

export function ResumeProvider({ children }: ResumeProviderProps) {
  const [hasResume, setHasResume] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const fetchResumeStatus = useCallback(async () => {
    try {
      setIsLoading(true);
      setError(null);
      const response = await apiClient.getResume();
      setHasResume(response.hasResume ?? false);
    } catch (err) {
      setError("Error al verificar el estado del CV");
      console.error(err);
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchResumeStatus();
  }, [fetchResumeStatus]);

  return (
    <ResumeContext.Provider
      value={{
        hasResume,
        isLoading,
        error,
        refetch: fetchResumeStatus,
      }}
    >
      {children}
    </ResumeContext.Provider>
  );
}
