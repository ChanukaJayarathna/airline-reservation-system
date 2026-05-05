.PHONY: help setup build up down logs clean backend-build frontend-build backend-run frontend-run

help:
	@echo "Airline Reservation System - Available makefile targets:"
	@echo ""
	@echo "  make setup              - Setup and start all services with Docker"
	@echo "  make build              - Build all Docker images"
	@echo "  make up                 - Start all Docker services"
	@echo "  make down               - Stop all Docker services"
	@echo "  make logs               - View Docker logs"
	@echo "  make clean              - Remove Docker containers and volumes"
	@echo ""
	@echo "Local Development:"
	@echo "  make backend-build      - Build backend locally"
	@echo "  make backend-run        - Run backend locally"
	@echo "  make frontend-build     - Build frontend locally"
	@echo "  make frontend-run       - Run frontend locally (dev server)"
	@echo ""

setup:
	@bash setup.sh

build:
	docker-compose build

up:
	docker-compose up -d
	@echo "Services started. Access the application at:"
	@echo "  Frontend: http://localhost:4200"
	@echo "  Backend: http://localhost:5080/api"

down:
	docker-compose down

logs:
	docker-compose logs -f

clean:
	docker-compose down -v
	docker system prune -f

backend-build:
	cd backend/AirlineReservation.Api && dotnet build

backend-run:
	cd backend/AirlineReservation.Api && dotnet run

frontend-build:
	cd frontend/airline-reservation-ui && npm install && npm run build

frontend-run:
	cd frontend/airline-reservation-ui && npm install && npm start

test-backend:
	cd backend/AirlineReservation.Api && dotnet test

test-frontend:
	cd frontend/airline-reservation-ui && npm test

rebuild-backend:
	docker-compose build --no-cache backend

rebuild-frontend:
	docker-compose build --no-cache frontend

restart-backend:
	docker-compose restart backend

restart-frontend:
	docker-compose restart frontend
