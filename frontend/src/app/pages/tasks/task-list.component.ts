import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { EMPTY, Subject, catchError, debounceTime, distinctUntilChanged, forkJoin, map, merge, switchMap } from 'rxjs';
import { apiError } from '../../core/api-error';
import { PRIORITY_OPTIONS, STATUS_OPTIONS, dueLabel, priorityLabel, statusLabel } from '../../core/labels';
import { Project, TaskItem, TaskPriority, TaskState, TaskSummary } from '../../core/models';
import { ProjectApi } from '../../core/project.api';
import { TaskApi } from '../../core/task.api';

@Component({
  selector: 'app-task-list',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatIconModule,
    MatMenuModule,
    MatProgressBarModule,
    MatSnackBarModule,
  ],
  templateUrl: './task-list.component.html',
})
export class TaskListComponent {
  private readonly tasksApi = inject(TaskApi);
  private readonly projectsApi = inject(ProjectApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  private readonly title = inject(Title);
  private readonly refresh$ = new Subject<void>();

  readonly statusOptions = STATUS_OPTIONS;
  readonly priorityOptions = PRIORITY_OPTIONS;
  readonly dueLabel = dueLabel;
  readonly statusLabel = statusLabel;
  readonly priorityLabel = priorityLabel;

  readonly searchControl = new FormControl('', { nonNullable: true });
  readonly projects = signal<Project[]>([]);
  readonly tasks = signal<TaskItem[]>([]);
  readonly summary = signal<TaskSummary | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly projectId = signal('');
  readonly status = signal<TaskState | ''>('');
  readonly priority = signal<TaskPriority | ''>('');
  readonly overdue = signal(false);
  readonly page = signal(1);
  readonly totalPages = signal(1);
  readonly totalCount = signal(0);

  constructor() {
    this.title.setTitle('Tasks · Meridian');
    this.projectsApi
      .list({ page: 1, pageSize: 50 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((page) => this.projects.set(page.items));

    this.searchControl.valueChanges
      .pipe(debounceTime(250), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((search) => this.patchQuery({ search: search.trim() || null, page: 1 }));

    merge(this.route.queryParamMap, this.refresh$.pipe(map(() => this.route.snapshot.queryParamMap)))
      .pipe(
        switchMap((params) => {
          const search = params.get('search') ?? '';
          this.projectId.set(params.get('projectId') ?? '');
          this.status.set((params.get('status') as TaskState | null) ?? '');
          this.priority.set((params.get('priority') as TaskPriority | null) ?? '');
          this.overdue.set(params.get('overdue') === 'true');
          this.page.set(Number(params.get('page') ?? '1') || 1);
          if (this.searchControl.value !== search) {
            this.searchControl.setValue(search, { emitEvent: false });
          }

          this.loading.set(true);
          this.error.set(null);
          return forkJoin({
            page: this.tasksApi.list({
              page: this.page(),
              pageSize: 8,
              projectId: this.projectId() || undefined,
              status: this.status() || undefined,
              priority: this.priority() || undefined,
              search: search || undefined,
              overdue: this.overdue() || undefined,
              sortBy: 'dueDate',
              sortDir: 'asc',
            }),
            summary: this.tasksApi.summary(this.projectId() || undefined),
          }).pipe(
            catchError((error: unknown) => {
              this.loading.set(false);
              this.error.set(apiError(error, 'Could not load tasks.'));
              this.tasks.set([]);
              return EMPTY;
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(({ page, summary }) => {
        this.tasks.set(page.items);
        this.summary.set(summary);
        this.totalCount.set(page.totalCount);
        this.totalPages.set(Math.max(page.totalPages, 1));
        this.loading.set(false);
      });
  }

  patchQuery(changes: Record<string, string | number | null>): void {
    const queryParams: Record<string, string | null> = {};
    for (const [key, value] of Object.entries(changes)) {
      queryParams[key] = value === null || value === '' ? null : String(value);
    }
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams,
      queryParamsHandling: 'merge',
    });
  }

  setStatus(task: TaskItem, status: TaskState): void {
    if (task.status === status) {
      return;
    }

    this.tasksApi
      .update(task.id, {
        projectId: task.projectId,
        title: task.title,
        description: task.description,
        status,
        priority: task.priority,
        dueDate: task.dueDate,
      })
      .subscribe({
        next: () => {
          this.snack.open('Status updated', 'Dismiss', { duration: 2500 });
          this.refresh$.next();
        },
        error: (error: unknown) => {
          this.snack.open(apiError(error, 'Could not update the task.'), 'Dismiss', { duration: 4000 });
        },
      });
  }

  filtersActive(): boolean {
    return Boolean(this.projectId() || this.status() || this.priority() || this.overdue() || this.searchControl.value);
  }
}
