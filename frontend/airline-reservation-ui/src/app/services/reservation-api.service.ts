import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { Booking, CreateBookingRequest, UpdateBookingRequest } from '../models/booking.model';
import { CreateFlightRequest, Flight, UpdateFlightRequest } from '../models/flight.model';

@Injectable({ providedIn: 'root' })
export class ReservationApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = 'http://localhost:5080/api';

  getFlights(): Observable<Flight[]> {
    return this.http.get<Flight[]>(`${this.baseUrl}/flights`);
  }

  createFlight(request: CreateFlightRequest): Observable<Flight> {
    return this.http.post<Flight>(`${this.baseUrl}/flights`, request);
  }

  updateFlight(id: number, request: UpdateFlightRequest): Observable<Flight> {
    return this.http.put<Flight>(`${this.baseUrl}/flights/${id}`, request);
  }

  deleteFlight(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/flights/${id}`);
  }

  getBookings(): Observable<Booking[]> {
    return this.http.get<Booking[]>(`${this.baseUrl}/bookings`);
  }

  createBooking(request: CreateBookingRequest): Observable<Booking> {
    return this.http.post<Booking>(`${this.baseUrl}/bookings`, request);
  }

  updateBooking(id: number, request: UpdateBookingRequest): Observable<Booking> {
    return this.http.put<Booking>(`${this.baseUrl}/bookings/${id}`, request);
  }

  deleteBooking(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/bookings/${id}`);
  }
}
