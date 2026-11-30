export type TaskState = 'Todo' | 'InProgress' | 'Done';
export type TaskPriority = 'Low' | 'Medium' | 'High' | 'Urgent';

export interface UserProfile {
  id: string;
  email: string;
  displayName: string;
}

export interface Session {
  accessToken: string;
  expiresAt: string;
  user: UserProfile;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface Project {
  id: string;
  name: string;
  description: string | null;
  taskCount: number;
  openTaskCount: number;
  createdAt: string;
  updatedAt: string;
}

export interface ProjectPayload {
  name: string;
  description: string | null;
}

export interface TaskItem {
  id: string;
  projectId: string;
  projectName: string;
  title: string;
  description: string | null;
  status: TaskState;
  priority: TaskPriority;
  dueDate: string | null;
  isOverdue: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface TaskPayload {
  projectId: string;
  title: string;
  description: string | null;
  status: TaskState;
  priority: TaskPriority;
  dueDate: string | null;
}

export interface TaskSummary {
  total: number;
  todo: number;
  inProgress: number;
  done: number;
  overdue: number;
}

export interface TaskListQuery {
  projectId?: string;
  status?: TaskState;
  priority?: TaskPriority;
  search?: string;
  overdue?: boolean;
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDir?: string;
}

export interface ProjectListQuery {
  search?: string;
  page?: number;
  pageSize?: number;
}
