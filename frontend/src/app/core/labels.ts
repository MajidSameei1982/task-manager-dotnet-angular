import { TaskPriority, TaskState } from './models';

export const STATUS_OPTIONS: { value: TaskState; label: string }[] = [
  { value: 'Todo', label: 'To do' },
  { value: 'InProgress', label: 'In progress' },
  { value: 'Done', label: 'Done' },
];

export const PRIORITY_OPTIONS: { value: TaskPriority; label: string }[] = [
  { value: 'Low', label: 'Low' },
  { value: 'Medium', label: 'Medium' },
  { value: 'High', label: 'High' },
  { value: 'Urgent', label: 'Urgent' },
];

export function statusLabel(value: TaskState): string {
  return STATUS_OPTIONS.find((option) => option.value === value)?.label ?? value;
}

export function priorityLabel(value: TaskPriority): string {
  return PRIORITY_OPTIONS.find((option) => option.value === value)?.label ?? value;
}

export function dueLabel(iso: string | null): string {
  if (!iso) {
    return 'No due date';
  }

  const [year, month, day] = iso.split('-').map(Number);
  if (!year || !month || !day) {
    return iso;
  }

  const date = new Date(year, month - 1, day);
  const today = new Date();
  today.setHours(0, 0, 0, 0);
  const diff = Math.round((date.getTime() - today.getTime()) / 86_400_000);
  const formatted = new Intl.DateTimeFormat('en', { month: 'short', day: 'numeric' }).format(date);

  if (diff === 0) return `Today · ${formatted}`;
  if (diff === 1) return `Tomorrow · ${formatted}`;
  if (diff === -1) return `Yesterday · ${formatted}`;
  return formatted;
}

export function toDateOnly(value: Date | null): string | null {
  if (!value) {
    return null;
  }

  const month = String(value.getMonth() + 1).padStart(2, '0');
  const day = String(value.getDate()).padStart(2, '0');
  return `${value.getFullYear()}-${month}-${day}`;
}

export function fromDateOnly(value: string | null): Date | null {
  if (!value) {
    return null;
  }

  const [year, month, day] = value.split('-').map(Number);
  if (!year || !month || !day) {
    return null;
  }

  return new Date(year, month - 1, day);
}
