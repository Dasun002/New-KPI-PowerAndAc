import { CommonModule } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import {
  PlatformAdminAnalyticsResponse,
  PlatformAdminAnalyticsService,
  PlatformAdminPlatformRow
} from '../../../../services/platform-admin-analytics.service';

@Component({
  selector: 'app-platform-admin-analytics',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './platform-admin-analytics.component.html',
  styleUrls: ['./platform-admin-analytics.component.scss']
})
export class PlatformAdminAnalyticsComponent implements OnInit {
  readonly monthNames = [
    'January', 'February', 'March', 'April', 'May', 'June',
    'July', 'August', 'September', 'October', 'November', 'December'
  ];

  selectedYear = new Date().getFullYear();
  selectedMonth: number | null = null;
  years: number[] = [this.selectedYear, this.selectedYear + 1];
  rows: PlatformAdminPlatformRow[] = [];
  historyNote = '';
  loading = false;
  error = '';

  constructor(private analyticsService: PlatformAdminAnalyticsService) {}

  get visibleMonths(): { value: number; label: string }[] {
    return this.monthNames
      .map((label, index) => ({ value: index + 1, label }))
      .filter(month => this.selectedMonth === null || month.value === this.selectedMonth);
  }

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.loading = true;
    this.error = '';

    this.analyticsService.getYear(this.selectedYear).subscribe({
      next: (response: PlatformAdminAnalyticsResponse) => {
        this.rows = response.rows;
        this.years = [...new Set([
          ...response.years,
          new Date().getFullYear(),
          new Date().getFullYear() + 1
        ])].sort((a, b) => b - a);
        this.historyNote = response.historyNote;
        this.loading = false;
      },
      error: (error: HttpErrorResponse) => {
        console.error('Failed to load Platform Admin monthly activity:', error);
        if (error.status === 404) {
          this.error = 'The backend does not have the Platform Admin activity API yet. Restart it with the latest code.';
        } else if (error.status === 500) {
          this.error = 'The backend could not load activity. Check the database connection and apply the PlatformDataEditLog migration.';
        } else if (error.status === 401 || error.status === 403) {
          this.error = 'You are not authorized to view Platform Admin activity.';
        } else {
          this.error = 'Could not load Platform Admin activity. Please try again.';
        }
        this.loading = false;
      }
    });
  }
}
