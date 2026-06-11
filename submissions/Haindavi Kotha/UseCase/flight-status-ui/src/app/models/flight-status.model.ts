/** Unified flight status vocabulary (mirrors the backend enum). */
export type FlightStatusCode =
  | 'OnTime'
  | 'Delayed'
  | 'Cancelled'
  | 'Diverted'
  | 'Unknown';

/** Shape of the result returned by GET /flights/status. */
export interface FlightStatusResult {
  flightNumber: string;
  date: string;
  status: FlightStatusCode;
  source: string | null;
  scheduledDepartureUtc: string | null;
  scheduledArrivalUtc: string | null;
  actualDepartureUtc: string | null;
  actualArrivalUtc: string | null;
  terminal: string | null;
  gate: string | null;
  delayReason: string | null;
  lastUpdatedUtc: string | null;
  message: string | null;
}
