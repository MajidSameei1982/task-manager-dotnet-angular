import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { apiError } from '../../core/api-error';
import { PRIORITY_OPTIONS, STATUS_OPTIONS, fromDateOnly, toDateOnly } from '../../core/labels';
import { Project, TaskPayload, TaskPriority, TaskState } from '../../core/models';
import { ProjectApi } from '../../core/project.api';
import { TaskApi } from '../../core/task.api';
import { ConfirmDialogComponent } from '../../shared/confirm-dialog.component';

@Component({
  selector: 'app-task-form',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatDatepickerModule,
    MatDialogModule,
    MatSnackBarModule,
  ],
  templateUrl: './task-form.component.html',
})
export class TaskFormComponent {
  private readonly fb = inject(FormBuilder);
  private readonly tasksApi = inject(TaskApi);
  private readonly projectsApi = inject(ProjectApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(MatSnackBar);
  private readonly title = inject(Title);
  private readonly destroyRef = inject(DestroyRef);

  readonly statusOptions = STATUS_OPTIONS;
  readonly priorityOptions = PRIORITY_OPTIONS;
  readonly projects = signal<Project[]>([]);
  readonly taskId = signal<string | null>(null);
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);

  readonly form = this.fb.group({
    projectId: this.fb.nonNullable.control('', Validators.required),
    title: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(200)]),
    description: this.fb.nonNullable.control('', Validators.maxLength(4000)),
    status: this.fb.nonNullable.control<TaskState>('Todo'),
    priority: this.fb.nonNullable.control<TaskPriority>('Medium'),
    dueDate: this.fb.control<Date | null>(null),
  });

  constructor() {
    this.projectsApi
      .list({ page: 1, pageSize: 50 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((page) => this.projects.set(page.items));

    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const id = params.get('id');
      this.taskId.set(id);
      this.title.setTitle(id ? 'Edit task · Meridian' : 'New task · Meridian');
      if (!id) {
        const projectId = this.route.snapshot.queryParamMap.get('projectId') ?? '';
        this.form.reset({
          projectId,
          title: '',
          description: '',
          status: 'Todo',
          priority: 'Medium',
          dueDate: null,
        });
        return;
      }

      this.loading.set(true);
      this.tasksApi.get(id).subscribe({
        next: (task) => {
          this.form.reset({
            projectId: task.projectId,
            title: task.title,
            description: task.description ?? '',
            status: task.status,
            priority: task.priority,
            dueDate: fromDateOnly(task.dueDate),
          });
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loading.set(false);
          this.error.set(apiError(error, 'Could not load the task.'));
        },
      });
    });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const payload: TaskPayload = {
      projectId: raw.projectId,
      title: raw.title.trim(),
      description: raw.description.trim() || null,
      status: raw.status,
      priority: raw.priority,
      dueDate: toDateOnly(raw.dueDate),
    };

    this.saving.set(true);
    this.error.set(null);
    const id = this.taskId();
    const request = id ? this.tasksApi.update(id, payload) : this.tasksApi.create(payload);
    request.subscribe({
      next: () => {
        this.saving.set(false);
        this.snack.open(id ? 'Task updated' : 'Task created', 'Dismiss', { duration: 2500 });
        void this.router.navigate(['/tasks']);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.error.set(apiError(error, 'Could not save the task.'));
      },
    });
  }

  remove(): void {
    const id = this.taskId();
    if (!id) {
      return;
    }

    this.dialog
      .open(ConfirmDialogComponent, {
        data: {
          title: 'Delete this task?',
          message: 'The task is removed for good. The project stays.',
        },
        width: '420px',
      })
      .afterClosed()
      .subscribe((confirmed) => {
        if (!confirmed) {
          return;
        }
        this.tasksApi.delete(id).subscribe({
          next: () => {
            this.snack.open('Task deleted', 'Dismiss', { duration: 2500 });
            void this.router.navigate(['/tasks']);
          },
          error: (error: unknown) => this.error.set(apiError(error, 'Could not delete the task.')),
        });
      });
  }
}
