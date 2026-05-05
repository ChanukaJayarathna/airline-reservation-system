import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';

import { Booking, CreateBookingRequest, UpdateBookingRequest } from './models/booking.model';
import { CreateFlightRequest, Flight, UpdateFlightRequest } from './models/flight.model';
import { ReservationApiService } from './services/reservation-api.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './app.html',
  styleUrl: './app.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App implements OnInit {
  private readonly api = inject(ReservationApiService);
  private readonly fb = inject(FormBuilder);

  readonly flights = signal<Flight[]>([]);
  readonly bookings = signal<Booking[]>([]);
  readonly loading = signal(false);
  readonly message = signal('');
  readonly error = signal('');
  readonly editingFlightId = signal<number | null>(null);
  readonly editingBookingId = signal<number | null>(null);

  readonly flightCount = computed(() => this.flights().length);
  readonly bookingCount = computed(() => this.bookings().length);
  readonly availableSeatCount = computed(() =>
    this.flights().reduce((total, flight) => total + flight.availableSeats, 0),
  );
  readonly reservedSeatCount = computed(() =>
    this.bookings().reduce((total, booking) => total + booking.seatCount, 0),
  );

  readonly flightStatuses = ['Scheduled', 'Delayed', 'Departed', 'Cancelled'];
  readonly bookingStatuses = ['Confirmed', 'Cancelled'];

  readonly flightForm = this.fb.nonNullable.group({
    flightNumber: ['', [Validators.required, Validators.maxLength(32)]],
    origin: ['', [Validators.required, Validators.maxLength(80)]],
    destination: ['', [Validators.required, Validators.maxLength(80)]],
    departureTime: ['', Validators.required],
    arrivalTime: ['', Validators.required],
    totalSeats: [120, [Validators.required, Validators.min(1)]],
    price: [199, [Validators.required, Validators.min(0)]],
    status: ['Scheduled', Validators.required],
  });

  readonly bookingForm = this.fb.nonNullable.group({
    flightId: [0, [Validators.required, Validators.min(1)]],
    passengerName: ['', [Validators.required, Validators.maxLength(120)]],
    passengerEmail: ['', [Validators.required, Validators.email]],
    seatCount: [1, [Validators.required, Validators.min(1)]],
    status: ['Confirmed', Validators.required],
  });

  ngOnInit(): void {
    this.refreshData();
  }

  refreshData(): void {
    this.loading.set(true);
    this.clearFeedback();

    forkJoin({
      flights: this.api.getFlights(),
      bookings: this.api.getBookings(),
    }).subscribe({
      next: ({ flights, bookings }) => {
        this.flights.set(flights);
        this.bookings.set(bookings);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.error.set('Unable to load flights and bookings from the API.');
      },
    });
  }

  submitFlight(): void {
    if (this.flightForm.invalid) {
      this.flightForm.markAllAsTouched();
      return;
    }

    const request = this.buildFlightRequest();
    const flightId = this.editingFlightId();
    const action = flightId === null
      ? this.api.createFlight(request)
      : this.api.updateFlight(flightId, request as UpdateFlightRequest);

    this.loading.set(true);
    action.subscribe({
      next: () => {
        this.finishAction(flightId === null ? 'Flight created.' : 'Flight updated.');
        this.resetFlightForm();
        this.refreshData();
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(this.extractErrorMessage(err, 'Unable to save the flight.'));
      },
    });
  }

  editFlight(flight: Flight): void {
    this.editingFlightId.set(flight.id);
    this.flightForm.patchValue({
      flightNumber: flight.flightNumber,
      origin: flight.origin,
      destination: flight.destination,
      departureTime: this.toDateTimeLocal(flight.departureTime),
      arrivalTime: this.toDateTimeLocal(flight.arrivalTime),
      totalSeats: flight.totalSeats,
      price: flight.price,
      status: flight.status,
    });
  }

  cancelFlightEdit(): void {
    this.resetFlightForm();
  }

  removeFlight(id: number): void {
    this.loading.set(true);
    this.api.deleteFlight(id).subscribe({
      next: () => {
        this.finishAction('Flight removed.');
        this.refreshData();
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(this.extractErrorMessage(err, 'Unable to delete the flight.'));
      },
    });
  }

  submitBooking(): void {
    if (this.bookingForm.invalid) {
      this.bookingForm.markAllAsTouched();
      return;
    }

    const request = this.buildBookingRequest();
    const bookingId = this.editingBookingId();
    const action = bookingId === null
      ? this.api.createBooking(request)
      : this.api.updateBooking(bookingId, request as UpdateBookingRequest);

    this.loading.set(true);
    action.subscribe({
      next: () => {
        this.finishAction(bookingId === null ? 'Booking created.' : 'Booking updated.');
        this.resetBookingForm();
        this.refreshData();
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(this.extractErrorMessage(err, 'Unable to save the booking.'));
      },
    });
  }

  editBooking(booking: Booking): void {
    this.editingBookingId.set(booking.id);
    this.bookingForm.patchValue({
      flightId: booking.flightId,
      passengerName: booking.passengerName,
      passengerEmail: booking.passengerEmail,
      seatCount: booking.seatCount,
      status: booking.status,
    });
  }

  cancelBookingEdit(): void {
    this.resetBookingForm();
  }

  removeBooking(id: number): void {
    this.loading.set(true);
    this.api.deleteBooking(id).subscribe({
      next: () => {
        this.finishAction('Booking removed.');
        this.refreshData();
      },
      error: (err) => {
        this.loading.set(false);
        this.error.set(this.extractErrorMessage(err, 'Unable to delete the booking.'));
      },
    });
  }

  flightLabel(flightId: number): string {
    const flight = this.flights().find((item) => item.id === flightId);
    return flight ? `${flight.flightNumber} · ${flight.origin} → ${flight.destination}` : `Flight #${flightId}`;
  }

  trackByFlightId(_: number, flight: Flight): number {
    return flight.id;
  }

  trackByBookingId(_: number, booking: Booking): number {
    return booking.id;
  }

  isFlightEditing(): boolean {
    return this.editingFlightId() !== null;
  }

  isBookingEditing(): boolean {
    return this.editingBookingId() !== null;
  }

  private buildFlightRequest(): CreateFlightRequest {
    return {
      flightNumber: this.flightForm.controls.flightNumber.value.trim(),
      origin: this.flightForm.controls.origin.value.trim(),
      destination: this.flightForm.controls.destination.value.trim(),
      departureTime: this.toIsoString(this.flightForm.controls.departureTime.value),
      arrivalTime: this.toIsoString(this.flightForm.controls.arrivalTime.value),
      totalSeats: Number(this.flightForm.controls.totalSeats.value),
      price: Number(this.flightForm.controls.price.value),
      status: this.flightForm.controls.status.value,
    };
  }

  private buildBookingRequest(): CreateBookingRequest {
    return {
      flightId: Number(this.bookingForm.controls.flightId.value),
      passengerName: this.bookingForm.controls.passengerName.value.trim(),
      passengerEmail: this.bookingForm.controls.passengerEmail.value.trim(),
      seatCount: Number(this.bookingForm.controls.seatCount.value),
    };
  }

  private resetFlightForm(): void {
    this.flightForm.reset({
      flightNumber: '',
      origin: '',
      destination: '',
      departureTime: '',
      arrivalTime: '',
      totalSeats: 120,
      price: 199,
      status: 'Scheduled',
    });
    this.editingFlightId.set(null);
  }

  private resetBookingForm(): void {
    this.bookingForm.reset({
      flightId: 0,
      passengerName: '',
      passengerEmail: '',
      seatCount: 1,
      status: 'Confirmed',
    });
    this.editingBookingId.set(null);
  }

  private finishAction(successMessage: string): void {
    this.loading.set(false);
    this.error.set('');
    this.message.set(successMessage);
  }

  private clearFeedback(): void {
    this.message.set('');
    this.error.set('');
  }

  private extractErrorMessage(error: unknown, fallback: string): string {
    const response = error as { error?: { message?: string } | string };
    if (typeof response.error === 'string') {
      return response.error;
    }

    if (response.error && typeof response.error === 'object' && 'message' in response.error) {
      return response.error.message ?? fallback;
    }

    return fallback;
  }

  private toDateTimeLocal(value: string): string {
    const date = new Date(value);
    const adjusted = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
    return adjusted.toISOString().slice(0, 16);
  }

  private toIsoString(value: string): string {
    return new Date(value).toISOString();
  }
}
