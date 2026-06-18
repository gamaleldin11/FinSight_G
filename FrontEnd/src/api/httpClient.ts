import axios from "axios";
import { useAuthStore } from "../store/authStore";

export const httpClient = axios.create({
  baseURL: import.meta.env.VITE_API_URL ?? "https://localhost:7124/api",
});

httpClient.interceptors.request.use((config) => {
  const token = useAuthStore.getState().token;

  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  return config;
});
