# Wanderlust Travel Agency

ASP.NET Core MVC app for a travel agency. Includes authentication, booking flow,
waiting list, PayPal payments, PDF generation, and email notifications.

## Prerequisites
- .NET SDK 8.0
- SQL Server LocalDB (default) or SQL Server

## Configure
- Update `src/TravelAgency.Web/appsettings.json` with your connection string and
  service credentials.
- For local overrides, use `src/TravelAgency.Web/appsettings.Development.json`
  (ignored by git) or .NET user secrets.

## Run
```bash
dotnet restore
dotnet ef database update --project src/TravelAgency.Web
dotnet run --project src/TravelAgency.Web
```

The app seeds initial data on startup.

## Notes
- Default DB uses LocalDB: `TravelAgencyDb`.
- PayPal and SMTP settings are required for payments and email features.
