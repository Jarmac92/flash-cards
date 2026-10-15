import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { EMPTY, Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SKIP_ERROR_TOAST } from '../tokens';

@Injectable({
  providedIn: 'root',
})
export class HttpService {
  baseUrl = environment.apiUrl;

  private readonly http = inject(HttpClient);

  get<T>(targetUrl: string): Observable<T> {
    return this.http.get<T>(`${this.baseUrl}/${targetUrl}`);
  }

  post<T>(targetUrl: string, payload: unknown = {}): Observable<T> {
    return this.http.post<T>(`${this.baseUrl}/${targetUrl}`, payload);
  }

  patch<T>(targetUrl: string, payload: unknown = {}): Observable<T> {
    return this.http.patch<T>(`${this.baseUrl}/${targetUrl}`, payload);
  }

  put<T>(targetUrl: string, payload: unknown = {}): Observable<T> {
    return this.http.put<T>(`${this.baseUrl}/${targetUrl}`, payload);
  }

  delete<T>(targetUrl: string, payload?: unknown): Observable<T> {
    return this.http.delete<T>(`${this.baseUrl}/${targetUrl}`, {
      body: payload,
    });
  }

  request<T>(
    method: 'PUT' | 'POST' | 'PATCH' | 'DELETE',
    path: string,
    payload?: unknown,
  ): Observable<HttpResponse<T>> {
    return this.http.request<T>(method, `${this.baseUrl}/${path}`, {
      body: payload,
      context: new HttpContext().set(SKIP_ERROR_TOAST, true),
      observe: 'response',
    });
  }
}
