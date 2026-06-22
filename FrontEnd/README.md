# FinSight Angular Frontend

This is the Angular frontend for the FinSight application.

## Setup

- Install dependencies with `npm install`
- Start development server with `npm start`
- Build production output with `npm run build`

## Project Structure

- `src/app` contains Angular components, services, guards, and routing
- `src/environments` contains environment configuration
- `src/styles.css` contains global application styles

## Notes

- Auth tokens are stored in `localStorage` and attached to API requests by an HTTP interceptor
- Forecast logic is encapsulated in `ForecastService` for single responsibility and testability
- Routing is protected by `AuthGuard`
