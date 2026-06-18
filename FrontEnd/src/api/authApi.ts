import { httpClient } from "./httpClient";

type LoginRequest = {
  userName: string;
  password: string;
};

type LoginResponse = {
  token: string;
  expiration?: string;
};

export async function login(request: LoginRequest): Promise<LoginResponse> {
  const response = await httpClient.post<LoginResponse>("/Account/Login", request);
  return response.data;
}
