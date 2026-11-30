import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { toParams } from './http-params';
import { PagedResult, Project, ProjectListQuery, ProjectPayload } from './models';

@Injectable({ providedIn: 'root' })
export class ProjectApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/projects`;

  list(query: ProjectListQuery = {}): Observable<PagedResult<Project>> {
    return this.http.get<PagedResult<Project>>(this.base, { params: toParams(query) });
  }

  get(id: string): Observable<Project> {
    return this.http.get<Project>(`${this.base}/${id}`);
  }

  create(payload: ProjectPayload): Observable<Project> {
    return this.http.post<Project>(this.base, payload);
  }

  update(id: string, payload: ProjectPayload): Observable<Project> {
    return this.http.put<Project>(`${this.base}/${id}`, payload);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }
}
