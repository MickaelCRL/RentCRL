import axios from "axios";
import { getAccessToken } from "./auth/accessToken";

const api = axios.create({
  baseURL: `${globalConfig.apiBaseUrl}`,
});

api.interceptors.request.use(async (config) => {
  const token = await getAccessToken();
  config.headers.set("Authorization", `Bearer ${token}`);
  return config;
});

export default api;
