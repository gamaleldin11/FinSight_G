# syntax=docker/dockerfile:1
# ---------------------------------------------------------------------------
# FinSight backend (.NET 10 Web API)
# Build context is the OUTER ./BackEnd folder (so the nested project path
# BackEnd/BackEnd.csproj resolves). BackEnd.Tests is intentionally NOT built
# into the runtime image.
# ---------------------------------------------------------------------------

# ---- Build stage ----------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first (leverages layer caching on unchanged dependencies)
COPY BackEnd/BackEnd.csproj BackEnd/
RUN dotnet restore BackEnd/BackEnd.csproj

# Copy the rest of the app source and publish
COPY BackEnd/ BackEnd/
RUN dotnet publish BackEnd/BackEnd.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---- Runtime stage --------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Kestrel listens on plain HTTP inside the container; TLS is terminated at Caddy.
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# curl is used by the compose healthcheck (hits /health/live)
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BackEnd.dll"]
