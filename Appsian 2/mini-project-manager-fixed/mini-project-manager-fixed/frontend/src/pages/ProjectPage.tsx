import React, { useEffect, useState } from "react";
import { useParams, Link } from "react-router-dom";
import { useAuth } from "../utils/auth.tsx";
type Task = { id: string; title: string; dueDate?: string; isCompleted: boolean; estimatedHours?: number };
type Project = { id: string; title: string; description?: string; tasks: Task[] };
export default function ProjectPage(){
  const { id } = useParams();
  const { api } = useAuth();
  const [project, setProject] = useState<Project | null>(null);
  const [title, setTitle] = useState("");
  const [dueDate, setDueDate] = useState("");
  const [fromDate, setFromDate] = useState("");
  const [toDate, setToDate] = useState("");
  const [hoursPerDay, setHoursPerDay] = useState(4);
  const [schedule, setSchedule] = useState<any[]>([]);
  const fetch = async () => {
    try {
      const res = await api.get(`/projects/${id}`);
      setProject(res.data);
    } catch { alert("Failed to load project"); }
  };
  useEffect(()=>{ if (id) fetch(); }, [id]);
  const addTask = async (e:any) => {
    e.preventDefault();
    try {
      const res = await api.post(`/projects/${id}/tasks`, { title, dueDate: dueDate || null });
      setProject(prev => prev ? { ...prev, tasks: [...prev.tasks, res.data] } : prev);
      setTitle(""); setDueDate("");
    } catch (err:any) { alert(err?.response?.data?.error ?? "Add task failed"); }
  };
  const toggle = async (taskId:string) => {
    try {
      const res = await api.put(`/tasks/${taskId}/toggle`);
      setProject(prev => prev ? { ...prev, tasks: prev.tasks.map((t:any)=> t.id===taskId ? res.data : t) } : prev);
    } catch { alert("Toggle failed"); }
  };
  const runSchedule = async () => {
    if (!fromDate || !toDate) return alert("Select dates");
    try {
      const res = await api.post(`/v1/projects/${id}/schedule`, { fromDate, toDate, workHoursPerDay: hoursPerDay });
      setSchedule(res.data.schedule);
    } catch { alert("Scheduler failed"); }
  };
  return (
    <div className="container mx-auto p-6">
      <Link to="/" className="text-blue-600">← Back</Link>
      <div className="bg-white p-4 rounded shadow mt-3">
        <h1 className="text-2xl font-bold">{project?.title}</h1>
        <p className="text-gray-600">{project?.description}</p>
        <h2 className="mt-4 font-semibold">Tasks</h2>
        <form onSubmit={addTask} className="flex gap-2 my-2">
          <input value={title} onChange={e=>setTitle(e.target.value)} placeholder="Task title" className="border p-2 rounded flex-1" />
          <input type="date" value={dueDate} onChange={e=>setDueDate(e.target.value)} className="border p-2 rounded" />
          <button className="bg-green-600 text-white px-3 py-1 rounded">Add</button>
        </form>
        <ul>
          {project?.tasks.map((t:any) => (
            <li key={t.id} className="flex justify-between items-center border-b py-2">
              <div>
                <label className="flex items-center gap-2">
                  <input type="checkbox" checked={t.isCompleted} onChange={()=>toggle(t.id)} />
                  <span className={t.isCompleted ? "line-through text-gray-500" : ""}>{t.title}</span>
                </label>
                <div className="text-xs text-gray-400">{t.dueDate ? new Date(t.dueDate).toLocaleDateString() : "No due date"}</div>
              </div>
            </li>
          ))}
        </ul>
        <h2 className="mt-4 font-semibold">Smart Scheduler</h2>
        <div className="flex gap-2 my-2">
          <input type="date" value={fromDate} onChange={e=>setFromDate(e.target.value)} className="border p-2 rounded" />
          <input type="date" value={toDate} onChange={e=>setToDate(e.target.value)} className="border p-2 rounded" />
          <input type="number" min={1} value={hoursPerDay} onChange={e=>setHoursPerDay(parseInt(e.target.value||"4"))} className="border p-2 rounded w-28" />
          <button onClick={runSchedule} className="bg-indigo-600 text-white px-3 py-1 rounded">Run</button>
        </div>
        {schedule.length > 0 && (
          <div className="mt-3">
            <h3 className="font-semibold">Schedule</h3>
            <ul>
              {schedule.map(s => (
                <li key={s.date} className="border p-2 my-1 rounded bg-gray-50">
                  <div className="font-medium">{s.date}</div>
                  <ul>
                    {s.tasks.map((tk:any) => (
                      <li key={tk.taskId}>{tk.title} — {tk.allocatedHours}h</li>
                    ))}
                  </ul>
                </li>
              ))}
            </ul>
          </div>
        )}
      </div>
    </div>
  );
}