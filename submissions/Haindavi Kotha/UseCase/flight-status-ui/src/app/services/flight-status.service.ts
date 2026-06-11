import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { FlightStatusResult } from '../models/flight-status.model';

/** Thin client over the Flight Status backend API. */
@Injectable({ providedIn: 'root' })
export class FlightStatusService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  /** Looks up the unified status for a flight number on a date (yyyy-MM-dd). */
  getStatus(flightNumber: string, date: string): Observable<FlightStatusResult> {
    const params = new HttpParams()
      .set('flightNumber', flightNumber)
      .set('date', date);

    return this.http.get<FlightStatusResult>(`${this.baseUrl}/flights/status`, {
      params,
    });
  }
}
