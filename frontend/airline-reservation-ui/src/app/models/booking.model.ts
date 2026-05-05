export interface Booking {
  id: number;
  bookingReference: string;
  flightId: number;
  flightNumber: string;
  passengerName: string;
  passengerEmail: string;
  seatCount: number;
  createdAt: string;
  status: string;
}

export interface CreateBookingRequest {
  flightId: number;
  passengerName: string;
  passengerEmail: string;
  seatCount: number;
}

export interface UpdateBookingRequest extends CreateBookingRequest {
  status: string;
}
