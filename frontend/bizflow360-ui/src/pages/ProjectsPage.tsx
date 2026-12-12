import React, { useCallback, useEffect, useState } from 'react';
import { FolderKanban, Plus } from 'lucide-react';
import { Card } from '../components/common/Card';
import { Button } from '../components/common/Button';
import { Input } from '../components/common/Input';
import { Badge } from '../components/common/Badge';
import { Modal } from '../components/common/Modal';
import { ErrorState } from '../components/feedback/ErrorState';
import { useToast } from '../context/ToastContext';
import { operationsService, type ProjectItem } from '../api/services/operationsService';

export const ProjectsPage: React.FC = () => {
  const { success, error: showError } = useToast();
  const [projects, setProjects] = useState<ProjectItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [projModal, setProjModal] = useState(false);
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [desc, setDesc] = useState('');

  const [taskModalProjectId, setTaskModalProjectId] = useState<string | null>(null);
  const [taskTitle, setTaskTitle] = useState('');
  const [taskPriority, setTaskPriority] = useState('Medium');

  const loadData = useCallback(async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const res = await operationsService.getProjects();
      setProjects(res.data ?? []);
    } catch (err) {
      setLoadError(err instanceof Error ? err.message : 'Failed to load projects.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleCreateProject = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      await operationsService.createProject({
        code,
        name,
        description: desc || undefined,
        startDate: new Date().toISOString().slice(0, 10),
      });
      success('Project created', `${name} added.`);
      setProjModal(false);
      setCode('');
      setName('');
      await loadData();
    } catch (err) {
      showError('Save failed', err instanceof Error ? err.message : 'Could not create project.');
    }
  };

  const handleAddTask = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!taskModalProjectId) return;
    try {
      await operationsService.addProjectTask(taskModalProjectId, { title: taskTitle, priority: taskPriority });
      success('Task added', taskTitle);
      setTaskModalProjectId(null);
      setTaskTitle('');
      await loadData();
    } catch (err) {
      showError('Save failed', err instanceof Error ? err.message : 'Could not add task.');
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold tracking-tight text-slate-900 dark:text-slate-100 flex items-center gap-2.5">
            <FolderKanban className="w-6 h-6 text-blue-600" />
            Projects &amp; Tasks
          </h1>
          <p className="text-sm text-slate-500 mt-1">Manage project milestones, tasks, and logged hours.</p>
        </div>
        <Button variant="primary" leftIcon={<Plus className="w-4 h-4" />} onClick={() => setProjModal(true)}>New Project</Button>
      </div>

      {loading ? (
        <Card className="p-8 text-center text-sm text-slate-500">Loading projects...</Card>
      ) : loadError ? (
        <ErrorState message={loadError} onRetry={loadData} />
      ) : (
        <div className="space-y-4">
          {projects.map((p) => (
            <Card
              key={p.id}
              title={`${p.code} — ${p.name}`}
              action={<Button size="sm" variant="outline" onClick={() => setTaskModalProjectId(p.id)}>Add Task</Button>}
            >
              {p.description && <p className="text-xs text-slate-500 mb-3">{p.description}</p>}
              <div className="space-y-2 text-sm">
                {p.tasks.map((t) => (
                  <div key={t.id} className="p-2.5 rounded-lg border border-slate-200 dark:border-slate-800 flex items-center justify-between gap-2">
                    <div>
                      <span className="font-medium">{t.title}</span>
                      <span className="text-xs text-slate-500 ml-2">{t.priority} • {t.loggedHours}h</span>
                    </div>
                    <div className="flex items-center gap-2">
                      <Badge variant={t.status === 'Done' ? 'success' : 'neutral'}>{t.status}</Badge>
                      {t.status !== 'Done' && (
                        <Button size="sm" variant="outline" onClick={async () => {
                          await operationsService.updateTaskStatus(t.id, 4, 1);
                          await loadData();
                        }}>Mark Done</Button>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            </Card>
          ))}
        </div>
      )}

      <Modal isOpen={projModal} onClose={() => setProjModal(false)} title="Create Project">
        <form onSubmit={handleCreateProject} className="space-y-3">
          <Input label="Code" value={code} onChange={(e) => setCode(e.target.value.toUpperCase())} required />
          <Input label="Project Name" value={name} onChange={(e) => setName(e.target.value)} required />
          <Input label="Description" value={desc} onChange={(e) => setDesc(e.target.value)} />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setProjModal(false)}>Cancel</Button>
            <Button type="submit" variant="primary">Create Project</Button>
          </div>
        </form>
      </Modal>

      <Modal isOpen={!!taskModalProjectId} onClose={() => setTaskModalProjectId(null)} title="Add Project Task">
        <form onSubmit={handleAddTask} className="space-y-3">
          <Input label="Task Title" value={taskTitle} onChange={(e) => setTaskTitle(e.target.value)} required />
          <Input label="Priority" value={taskPriority} onChange={(e) => setTaskPriority(e.target.value)} />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="outline" onClick={() => setTaskModalProjectId(null)}>Cancel</Button>
            <Button type="submit" variant="primary">Add Task</Button>
          </div>
        </form>
      </Modal>
    </div>
  );
};

export default ProjectsPage;
