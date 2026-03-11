import type { HelloWorldResponse, BrowserTestRequest, BrowserTestResponse } from '@/types/api';

const API_BASE_URL = '/api';

export const apiClient = {
  async getHelloWorld(): Promise<HelloWorldResponse> {
    const response = await fetch(`${API_BASE_URL}/hello`);

    if (!response.ok) {
      throw new Error(`HTTP error! status: ${response.status}`);
    }

    return response.json();
  },

  async testBrowser(request: BrowserTestRequest): Promise<BrowserTestResponse> {
    const response = await fetch(`${API_BASE_URL}/browser/test`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
      },
      body: JSON.stringify(request),
    });

    if (!response.ok) {
      throw new Error(`HTTP error! status: ${response.status}`);
    }

    return response.json();
  },
};
