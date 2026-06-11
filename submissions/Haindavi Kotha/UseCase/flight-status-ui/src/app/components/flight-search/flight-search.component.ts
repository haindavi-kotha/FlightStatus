import { Component, EventEmitter, Input, Output } from '@angular/core';
import { FormsModule } from '@angular/forms';

/** The values emitted when a search is submitted. */
export interface FlightSearchCriteria {
  flightNumber: string;
  date: string;
}

/**
 * Search form: a flight-number text input and a date picker. Performs lightweight
 * client-side validation and emits the criteria on submit.
 */
@Component({
  selector: 'app-flight-search',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './flight-search.component.html',
  styleUrl: './flight-search.component.css',
})
export class FlightSearchComponent {
  /** Disables the submit button while a request is in flight. */
  @Input() loading = false;

  /** Emits validated search criteria. */
  @Output() readonly search = new EventEmitter<FlightSearchCriteria>();

  flightNumber = '';
  date = '';

  submit(): void {
    const flightNumber = this.flightNumber.trim();
    if (!flightNumber || !this.date) {
      return;
    }

    this.search.emit({ flightNumber, date: this.date });
  }
}
