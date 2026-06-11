import { NgIf } from '@angular/common';
import { Component, inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import {
  FlightSearchComponent,
  FlightSearchCriteria,
} from './components/flight-search/flight-search.component';
import { FlightResultCardComponent } from './components/flight-result-card/flight-result-card.component';
import { FlightStatusResult } from './models/flight-status.model';
import { FlightStatusService } from './services/flight-status.service';

/** Container component: orchestrates search, loading, result and error states. */
@Component({
  selector: 'app-root',
  standalone: true,
  imports: [NgIf, FlightSearchComponent, FlightResultCardComponent],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css',
})
export class AppComponent {
  private readonly flightStatus = inject(FlightStatusService);

  loading = false;
  result: FlightStatusResult | null = null;
  error: string | null = null;

  onSearch(criteria: FlightSearchCriteria): void {
    this.loading = true;
    this.error = null;
    this.result = null;

    this.flightStatus.getStatus(criteria.flightNumber, criteria.date).subscribe({
      next: (result) => {
        this.result = result;
        this.loading = false;
      },
      error: (err: HttpErrorResponse) => {
        this.error = this.toMessage(err);
        this.loading = false;
      },
    });
  }

  /** Turns an HTTP error into a friendly, user-facing message. */
  private toMessage(err: HttpErrorResponse): string {
    if (err.status === 0) {
      return 'Could not reach the Flight Status API. Is the backend running?';
    }
    if (err.status === 400) {
      return 'Please provide a valid flight number and date.';
    }
    return `Something went wrong (HTTP ${err.status}). Please try again.`;
  }
}
