import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { toParams } from './http-params';
import { PagedResult, TaskItem, TaskListQuery, TaskPayload, TaskSummary } from './models';

@Injectable({ providedIn: 'root' })
export class TaskApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/tasks`;

  list(query: TaskListQuery): Observable<PagedResult<TaskItem>> {
    return this.http.get<PagedResult<TaskItem>>(this.base, { params: toParams(query) });
  }

  summary(projectId?: string): Observable<TaskSummary> {
    return this.http.get<TaskSummary>(`${this.base}/summary`, {
      params: toParams({ projectId }),
    });
  }

  get(id: string): Observable<TaskItem> {
    return this.http.get<TaskItem>(`${this.base}/${id}`);
  }

  create(payload: TaskPayload): Observable<TaskItem> {
    return this.http.post<TaskItem>(this.base, payload);
  }

  update(id: string, payload: TaskPayload): Observable<TaskItem> {
    return this.http.put<TaskItem>(`${this.base}/${id}`, payload);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
