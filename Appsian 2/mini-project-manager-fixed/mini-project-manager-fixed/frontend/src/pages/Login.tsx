import React, { useState } from "react";
import { useNavigate, Link } from "react-router-dom";
import { useAuth } from "../utils/auth.tsx";
export default function Login(){
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const { setToken, api } = useAuth();
  const navigate = useNavigate();
  const submit = async (e: any) => {
    e.preventDefault();
    try {
      const res = await api.post("/auth/login", { username, password });
      setToken(res.data.token);
      navigate("/");
    } catch (err: any) {
      alert(err?.response?.data?.error ?? "Login failed");
    }
  };
  return (
    <div className="min-h-screen flex items-center">
      <div className="container mx-auto p-6 bg-white shadow rounded">
        <h1 className="text-2xl font-bold mb-4">Login</h1>
        <form onSubmit={submit} className="space-y-3">
          <input className="w-full border p-2 rounded" placeholder="Username" value={username} onChange={e=>setUsername(e.target.value)} />
          <input type="password" className="w-full border p-2 rounded" placeholder="Password" value={password} onChange={e=>setPassword(e.target.value)} />
          <div className="flex items-center justify-between">
            <button className="bg-blue-600 text-white px-4 py-2 rounded">Login</button>
            <Link to="/register" className="text-blue-600">Register</Link>
          </div>
        </form>
      </div>
    </div>
  );
}