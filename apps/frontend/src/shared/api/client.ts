import { JobSearchApiClient } from "@/services/api/JobSearchApiClient";

// Use empty string for baseUrl so requests go through Vite proxy
// The proxy forwards /api/* requests to http://localhost:5000
export const apiClient = new JobSearchApiClient("");
