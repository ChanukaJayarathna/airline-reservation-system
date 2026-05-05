# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["AirlineReservation.Api.csproj", "./"]
RUN dotnet restore "AirlineReservation.Api.csproj"

COPY . .
RUN dotnet build "AirlineReservation.Api.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "AirlineReservation.Api.csproj" -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .

EXPOSE 5080

ENTRYPOINT ["dotnet", "AirlineReservation.Api.dll"]
