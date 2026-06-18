import { httpClient } from "./httpClient";

export type ForecastSummary = {
  forecastDate: string;
  cash30Days: number;
  cash60Days: number;
  cash90Days: number;
  revenue30Days: number;
  expense30Days: number;
  riskLevel: string;
  aiExplanation: string;
};

export async function getLatestForecast(): Promise<ForecastSummary> {
  const response = await httpClient.get<ForecastSummary>("/Forecast/latest");
  return response.data;
}

export async function generateForecast(): Promise<ForecastSummary> {
  const response = await httpClient.post<ForecastSummary>("/Forecast/generate");
  return response.data;
}
