import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { apiError } from '../../core/api-error';
import { ProjectApi } from '../../core/project.api';

@Component({
  selector: 'app-project-form',
  imports: [ReactiveFormsModule, RouterLink, MatFormFieldModule, MatInputModule, MatButtonModule, MatSnackBarModule],
  templateUrl: './project-form.component.html',
})
export class ProjectFormComponent {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(ProjectApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly snack = inject(MatSnackBar);
  private readonly title = inject(Title);
  private readonly destroyRef = inject(DestroyRef);

  readonly projectId = signal<string | null>(null);
  readonly saving = signal(false);
  readonly error = signal<string | null>(null);
  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(120)]],
    description: ['', Validators.maxLength(2000)],
  });

  constructor() {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const id = params.get('id');
      this.projectId.set(id);
      this.title.setTitle(id ? 'Edit project · Meridian' : 'New project · Meridian');
      if (!id) {
        this.form.reset({ name: '', description: '' });
        return;
      }

      this.api.get(id).subscribe({
        next: (project) => this.form.reset({ name: project.name, description: project.description ?? '' }),
        error: (error: unknown) => this.error.set(apiError(error, 'Could not load the project.')),
      });
    });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const payload = { name: raw.name.trim(), description: raw.description.trim() || null };
    this.saving.set(true);
    this.error.set(null);
    const id = this.projectId();
    const request = id ? this.api.update(id, payload) : this.api.create(payload);
    request.subscribe({
      next: () => {
        this.saving.set(false);
        this.snack.open(id ? 'Project updated' : 'Project created', 'Dismiss', { duration: 2500 });
        void this.router.navigate(['/projects']);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.error.set(apiError(error, 'Could not save the project.'));
      },
    });
  }
}
