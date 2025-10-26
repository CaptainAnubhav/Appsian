import React, { createContext, useContext, useState } from "react";
import axios from "axios";
type AuthContextType = { token: string | null; setToken: (t: string | null) => void; api: any };
const AuthContext = createContext<AuthContextType>({ token: null, setToken: () => {}, api: axios });
export const AuthProvider = ({ children }: any) => {
  const [token, setTokenState] = useState<string | null>(localStorage.getItem("token"));
  const setToken = (t: string | null) => {
    if (t) localStorage.setItem("token", t); else localStorage.removeItem("token");
    setTokenState(t);
  };
  const api = axios.create({ baseURL: "http://localhost:5001/api" });
  api.interceptors.request.use(config => {
    const tk = localStorage.getItem("token");
    if (tk) config.headers = { ...config.headers, Authorization: `Bearer ${tk}` };
    return config;
  });
  return <AuthContext.Provider value={{ token, setToken, api }}>{children}</AuthContext.Provider>;
};
export const useAuth = () => useContext(AuthContext);