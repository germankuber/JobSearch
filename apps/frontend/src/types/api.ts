export interface HelloWorldResponse {
  message: string;
  timestamp: string;
}

export interface BrowserTestRequest {
  searchTerm: string;
}

export interface BrowserTestResponse {
  searchTerm: string;
  firstResultTitle: string;
  firstResultUrl: string;
  screenshot: string | null;
  loadTimeMs: number;
  timestamp: string;
}

export interface ApiError {
  message: string;
  statusCode: number;
}
