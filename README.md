# MediSpace

*One Space, Endless Possibilities.*

Multi Media Room Reservation System.

A beginner-friendly ASP.NET Core MVC project for a single school venue: the Multi Media Room.

## Technology
- Visual Studio 2022
- ASP.NET Core MVC / .NET 9
- Entity Framework Core 9
- SQLite for local development; SQL Server for production
- Bootstrap 5.3.3 (CDN)
- C# OOP: inheritance, encapsulation through model properties/validation, abstraction through an interface, and polymorphism through the service implementation

## Before opening
Install:
1. Visual Studio with the **ASP.NET and web development** workload.
2. .NET 9 SDK.

> .NET 9 reached end of support on November 10, 2026. This project targets .NET 9 because that was the requested framework. For a new production project, consider a supported LTS framework and matching EF Core version.

## Open in Visual Studio
1. Extract the ZIP file.
2. Open `MultiMediaRoomReservationSystem.csproj` in Visual Studio 2022.
3. Wait for NuGet package restore to finish.
4. Run the app in Development; it creates and uses the local SQLite database automatically. Configure production connection strings through environment variables, not source files.

## Database setup
Development uses SQLite in `reservation.db`; the app creates the schema automatically. In production, the app applies the checked-in Entity Framework migrations at startup. Set `ConnectionStrings__DefaultConnection` to the host-provided SQL Server connection string before starting the production app.

## Run
Press `Ctrl + F5`. The application opens on the Reservations page.

## Sign in (users and administrator)
There is one sign-in page. You do **not** choose "user" or "admin": the role saved on the account decides where you land.

| Account | How it is created | Lands on |
|---|---|---|
| **User** | Anyone can press *Create an account* on the sign-in page | User dashboard (`/Reservations`) |
| **Administrator** | Created automatically at startup when `Admin__Email` and `Admin__Password` are configured | Admin dashboard (`/Admin`) |

Set `Admin__Name`, `Admin__Email`, and `Admin__Password` as environment variables on the host. For local development, use .NET user secrets. There is no default administrator password.

## Current functionality
**Users**
- Register / sign in, with their own dashboard showing only their requests.
- Create a request: purpose, **things needed for the event**, date, start/end time, attendees (**maximum 150**), and a **required request letter** (PDF, Word, JPG or PNG, up to 5 MB).
- Edit or cancel a request while it is still pending.
- See the administrator's decision, comment, and the time the room may be used until.

**Administrator** (separate sidebar interface)
- Dashboard: pending queue, approved schedule, totals.
- Filter all reservations by status, download the request letter.
- Approve or disapprove, with a comment (required when disapproving) and the time the room may be used **until**.
- Delete reservations.

**Rules**
- There is no maximum number of hours and no fixed opening hours; the administrator sets the "use until" time when approving.
- Overlapping pending/approved requests on the same date are blocked.

## Upgrading an existing database
- **SQL Server:** the new migration `AddAccountsAndReservationDetails` runs automatically at startup (or `Update-Database`). Old reservations are kept; they simply have no owner or letter.
- **SQLite (development):** if an old `reservation.db` is found, it is renamed to `reservation.db.old-<time>` and a new one is created.

## Notes
- Passwords are stored hashed. Letters are stored in the database, and only the owner or an administrator can download them.
- Change the default administrator password before putting the site online.
