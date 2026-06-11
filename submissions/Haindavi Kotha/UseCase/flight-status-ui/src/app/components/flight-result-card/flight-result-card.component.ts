import { DatePipe, NgIf } from '@angular/common';
import { Component, Input } from '@angular/core';
import {
  FlightStatusCode,
  FlightStatusResult,
} from '../../models/flight-status.model';

/**
 * Displays a single unified flight status with colour coding. AeroTrack-only fields
 * (gate, terminal, delay reason) and times render only when present.
 */
@Component({
  selector: 'app-flight-result-card',
  standalone: true,
  imports: [NgIf, DatePipe],
  templateUrl: './flight-result-card.component.html',
  styleUrl: './flight-result-card.component.css',
})
export class FlightResultCardComponent {
  @Input({ required: true }) result!: FlightStatusResult;

  /** Maps the unified status to a colour class per the brief's colour coding. */
  get statusClass(): string {
    const map: Record<FlightStatusCode, string> = {
      OnTime: 'status--green',
      Delayed: 'status--amber',
      Cancelled: 'status--red',
      Diverted: 'status--red',
      Unknown: 'status--grey',
    };
    return map[this.result.status] ?? 'status--grey';
  }
}
