# Airline Reservation System

A full-stack web application for managing airline flights and bookings. Built with Angular, ASP.NET Core, and MySQL.

## Technology Stack

- **Frontend**: Angular 21 with TypeScript and reactive forms
- **Backend**: ASP.NET Core 8.0 Web API
- **Database**: MySQL 8.0
- **Containerization**: Docker & Docker Compose

## Project Structure

```
airline-reservation/
├── frontend/
│   └── airline-reservation-ui/          # Angular application
│       ├── src/
│       │   ├── app/
│       │   │   ├── models/              # TypeScript models
│       │   │   ├── services/            # API service
│       │   │   ├── app.ts               # Root component
│       │   │   └── app.html             # Main template
│       │   ├── main.ts
│       │   └── styles.scss
│       ├── Dockerfile                   # Multi-stage build for frontend
│       ├── nginx.conf                   # Nginx configuration
│       └── package.json
├── backend/
│   └── AirlineReservation.Api/          # ASP.NET Core API
│       ├── Controllers/                 # API endpoints
│       ├── Models/                      # Domain models
│       ├── Data/                        # Repository layer
│       ├── Dtos/                        # Data transfer objects
│       ├── Program.cs                   # Application setup
│       ├── appsettings.json             # Configuration
│       ├── AirlineReservation.Api.csproj
│       └── Dockerfile                   # Multi-stage build for backend
├── docker-compose.yml                   # Multi-container orchestration
└── README.md                            # This file

```

## Features

### Flight Management
- Create, read, update, and delete flights
- Track available and total seats
- Manage flight status (Scheduled, Delayed, Departed, Cancelled)
- View real-time flight inventory

### Booking Management
- Create passenger bookings
- Reserve seats on flights
- Update booking details
- Cancel reservations
- Automatic booking reference generation

### Real-time Dashboard
- Live flight roster with routes and times
- Reservation ledger with passenger information
- Available seat tracking
- Performance metrics and statistics

## Prerequisites

- Docker and Docker Compose (for containerized deployment)
- OR
- .NET 8.0 SDK (for local backend development)
- Node.js 20+ (for local frontend development)
- MySQL 8.0 (for local database)

## Getting Started

### Option 1: Docker Compose (Recommended)

1. Clone the repository:
```bash
git clone <repository-url>
cd airline-reservation
```

2. Build and start all services:
```bash
docker-compose up --build
```

3. Access the application:
- **Frontend**: http://localhost:4200
- **Backend API**: http://localhost:5080/api
- **API Documentation**: http://localhost:5080/openapi/v1.json

4. Stop the services:
```bash
docker-compose down
```

### Option 2: Local Development

#### Backend Setup
1. Navigate to the backend directory:
```bash
cd backend/AirlineReservation.Api
```

2. Ensure MySQL is running locally with the following configuration:
   - Host: `localhost`
   - Port: `3306`
   - Database: `airline_reservation`
   - User: `airline_user`
   - Password: `airline_password`

3. Run the backend:
```bash
dotnet run
```

The API will be available at `http://localhost:5080`

#### Frontend Setup
1. Navigate to the frontend directory:
```bash
cd frontend/airline-reservation-ui
```

2. Install dependencies:
```bash
npm install
```

3. Start the development server:
```bash
npm start
```

The frontend will be available at `http://localhost:4200`

## Database Schema

### Flights Table
- `id`: Primary key (auto-increment)
- `flight_number`: Unique flight identifier
- `origin`: Departure city
- `destination`: Arrival city
- `departure_time`: Scheduled departure
- `arrival_time`: Scheduled arrival
- `total_seats`: Total seat capacity
- `available_seats`: Current available seats
- `price`: Ticket price
- `status`: Flight status

### Bookings Table
- `id`: Primary key (auto-increment)
- `booking_reference`: Unique booking reference
- `flight_id`: Foreign key to flights
- `passenger_name`: Passenger full name
- `passenger_email`: Passenger email
- `seat_count`: Number of seats reserved
- `created_at`: Booking creation timestamp
- `status`: Booking status

## API Endpoints

### Flights
- `GET /api/flights` - Get all flights
- `GET /api/flights/{id}` - Get specific flight
- `POST /api/flights` - Create new flight
- `PUT /api/flights/{id}` - Update flight
- `DELETE /api/flights/{id}` - Delete flight

### Bookings
- `GET /api/bookings` - Get all bookings
- `GET /api/bookings/{id}` - Get specific booking
- `POST /api/bookings` - Create new booking
- `PUT /api/bookings/{id}` - Update booking
- `DELETE /api/bookings/{id}` - Delete booking

## Configuration

### Backend Configuration (appsettings.json)

```json
{
  "ConnectionStrings": {
    "AirlineReservation": "Server=localhost;Port=3306;Database=airline_reservation;User=airline_user;Password=airline_password;TreatTinyAsBoolean=true;"
  },
  "Cors": {
    "AllowedOrigin": "http://localhost:4200"
  }
}
```

### Docker Environment Variables

Update `docker-compose.yml` to customize:
- `MYSQL_PASSWORD`: MySQL user password
- `MYSQL_ROOT_PASSWORD`: MySQL root password
- `Cors__AllowedOrigin`: CORS allowed origin

## Development Workflow

### Frontend Development
```bash
cd frontend/airline-reservation-ui
npm install
npm start
```

### Backend Development
```bash
cd backend/AirlineReservation.Api
dotnet restore
dotnet build
dotnet run
```

### Build Production Artifacts

**Frontend:**
```bash
cd frontend/airline-reservation-ui
npm run build
```

**Backend:**
```bash
cd backend/AirlineReservation.Api
dotnet publish -c Release
```

## Deployment

### Docker Deployment
1. Build and push images to your container registry
2. Deploy using docker-compose or orchestration platform (Kubernetes, etc.)

### Cloud Deployment Options
- **Azure**: Azure App Service, Azure Container Instances
- **AWS**: ECS, Elastic Beanstalk, EKS
- **Google Cloud**: Cloud Run, GKE
- **DigitalOcean**: App Platform

## Troubleshooting

### Backend Connection Issues
- Ensure MySQL is running and accessible
- Verify connection string in `appsettings.json`
- Check MySQL port (default: 3306)

### Frontend Not Loading
- Verify backend API is running
- Check CORS configuration
- Clear browser cache and try again

### Docker Issues
- Ensure Docker daemon is running
- Check Docker disk space with `docker system df`
- View logs with `docker-compose logs -f`

## Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit changes (`git commit -m 'Add amazing feature'`)
4. Push to branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

## License

This project is licensed under the MIT License - see LICENSE file for details.

## Support

For issues and discussions:
1. Check existing GitHub issues
2. Review the troubleshooting section
3. Create a new issue with detailed information

## Roadmap

- [ ] User authentication and authorization
- [ ] Payment processing integration
- [ ] Email notifications
- [ ] Advanced search and filtering
- [ ] Analytics dashboard
- [ ] Mobile app (React Native)
- [ ] Real-time notifications (SignalR)
