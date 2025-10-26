import React, { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useAuth } from "../utils/auth.tsx";
type Project = { id: string; title: string; description?: string; createdAt: string };
export default function Dashboard(){
  const { api, setToken } = useAuth();
  const [projects, setProjects] = useState<Project[]>([]);
  const [title, setTitle] = useState("");
  const [desc, setDesc] = useState("");
  const navigate = useNavigate();
  const fetchProjects = async () => {
    try {
      const res = await api.get("/projects");
      setProjects(res.data);
    } catch (err:any) {
      if (err.response?.status === 401) { setToken(null); navigate("/login"); }
      else alert("Failed to load projects");
    }
  };
  useEffect(()=>{ fetchProjects(); }, []);
  const create = async (e:any) => {
    e.preventDefault();
    try {
      const res = await api.post("/projects", { title, description: desc });
      setProjects(prev => [...prev, res.data]);
      setTitle(""); setDesc("");
    } catch (err:any) {  }
  };
  const del = async (id:string) => {
    if (!confirm("Delete project?")) return;
    try {
      await api.delete(`/projects/${id}`);
      setProjects(prev => prev.filter(p=>p.id !== id));
    } catch { alert("Delete failed"); }
  };
  return (
    <div className="container mx-auto p-6">
      <div className="flex justify-between items-center mb-4">
        <h1 className="text-2xl font-bold">Projects</h1>
        <button className="bg-red-500 text-white px-3 py-1 rounded" onClick={()=>{ setToken(null); navigate("/login"); }}>Logout</button>
      </div>
      <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
        <div className="bg-white p-4 rounded shadow">
          <h2 className="font-semibold mb-2">Create Project</h2>
          <form onSubmit={create} className="space-y-2">
            <input className="w-full border p-2 rounded" placeholder="Title" value={title} onChange={e=>setTitle(e.target.value)} />
            <textarea className="w-full border p-2 rounded" placeholder="Description" value={desc} onChange={e=>setDesc(e.target.value)} />
            <button className="bg-blue-600 text-white px-4 py-2 rounded">Create</button>
          </form>
        </div>
        <div>
          {projects.map(p => (
            <div key={p.id} className="bg-white p-4 rounded shadow mb-3">
              <div className="flex justify-between">
                <div>
                  <Link to={`/projects/${p.id}`} className="text-lg font-semibold">{p.title}</Link>
                  <div className="text-sm text-gray-500">{p.description}</div>
                </div>
                <div>
                  <button className="text-sm text-red-600" onClick={()=>del(p.id)}>Delete</button>
                </div>
              </div>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}