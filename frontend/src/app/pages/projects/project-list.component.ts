import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { apiError } from '../../core/api-error';
import { Project } from '../../core/models';
import { ProjectApi } from '../../core/project.api';
import { ConfirmDialogComponent } from '../../shared/confirm-dialog.component';

@Component({
  selector: 'app-project-list',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatIconModule,
    MatFormFieldModule,
    MatInputModule,
    MatDialogModule,
    MatSnackBarModule,
  ],
  templateUrl: './project-list.component.html',
})
export class ProjectListComponent {
  private readonly api = inject(ProjectApi);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(MatSnackBar);
  private readonly title = inject(Title);
  private readonly destroyRef = inject(DestroyRef);

  readonly searchControl = new FormControl('', { nonNullable: true });
  readonly projects = signal<Project[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  constructor() {
    this.title.setTitle('Projects · Meridian');
    this.searchControl.valueChanges
      .pipe(debounceTime(250), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.load());
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.list({ search: this.searchControl.value.trim() || undefined, page: 1, pageSize: 50 }).subscribe({
      next: (page) => {
        this.projects.set(page.items);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.error.set(apiError(error, 'Could not load projects.'));
      },
    });
  }

  remove(project: Project): void {
    this.dialog
      .open(ConfirmDialogComponent, {
        data: {
          title: `Delete ${project.name}?`,
          message: 'The project and every task inside it will be removed.',
        },
        width: '420px',
      })
      .afterClosed()
      .subscribe((confirmed) => {
        if (!confirmed) {
          return;
        }
        this.api.delete(project.id).subscribe({
          next: () => {
            this.snack.open('Project deleted', 'Dismiss', { duration: 2500 });
            this.load();
          },
          error: (error: unknown) => this.snack.open(apiError(error, 'Could not delete the project.'), 'Dismiss', { duration: 4000 }),
        });
      });
  }
}
