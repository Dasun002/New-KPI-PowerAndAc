import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface PlatformAdminMonthStatus {
  month: number;
  submitted: boolean;
  recordCount: number;
  editorName: string | null;
  editedAt: string | null;
}

export interface PlatformAdminPlatformRow {
  userId: number;
  adminName: string;
  serviceId: string;
  pageId: number;
  platformName: string;
  months: PlatformAdminMonthStatus[];
}

export interface PlatformAdminAnalyticsResponse {
  year: number;
  years: number[];
  rows: PlatformAdminPlatformRow[];
  historyNote: string;
}

@Injectable({
  providedIn: 'root'
})
export class PlatformAdminAnalyticsService {
  private readonly apiUrl = `${environment.apiUrl}/platform-admin-analytics`;

  constructor(private http: HttpClient) {}

  getYear(year: number): Observable<PlatformAdminAnalyticsResponse> {
    return this.http.get<PlatformAdminAnalyticsResponse>(this.apiUrl, {
      params: { year: year.toString() }
    });
  }
}
