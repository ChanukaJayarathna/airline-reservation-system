#!/bin/bash

# Color codes for output
RED='\033[0;31m'
GREEN='\033[0;32m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

echo -e "${BLUE}=== Airline Reservation System Setup ===${NC}\n"

# Check if Docker is installed
if ! command -v docker &> /dev/null; then
    echo -e "${RED}Error: Docker is not installed${NC}"
    exit 1
fi

# Check if Docker Compose is installed
if ! command -v docker-compose &> /dev/null; then
    echo -e "${RED}Error: Docker Compose is not installed${NC}"
    exit 1
fi

# Build and start services
echo -e "${BLUE}Building Docker images...${NC}"
docker-compose build

if [ $? -ne 0 ]; then
    echo -e "${RED}Error: Docker build failed${NC}"
    exit 1
fi

echo -e "${BLUE}Starting services...${NC}"
docker-compose up -d

if [ $? -ne 0 ]; then
    echo -e "${RED}Error: Docker start failed${NC}"
    exit 1
fi

# Wait for services to be healthy
echo -e "${BLUE}Waiting for services to be ready...${NC}"
sleep 10

# Check if services are running
if docker-compose ps | grep -q "Up"; then
    echo -e "${GREEN}✓ Services started successfully${NC}\n"
    echo -e "${BLUE}Access the application:${NC}"
    echo -e "Frontend: ${GREEN}http://localhost:4200${NC}"
    echo -e "Backend API: ${GREEN}http://localhost:5080/api${NC}"
    echo -e "MySQL: ${GREEN}localhost:3306${NC}\n"
    echo -e "${BLUE}To view logs:${NC}"
    echo "  docker-compose logs -f"
    echo -e "\n${BLUE}To stop services:${NC}"
    echo "  docker-compose down"
else
    echo -e "${RED}Error: Services failed to start${NC}"
    docker-compose logs
    exit 1
fi
