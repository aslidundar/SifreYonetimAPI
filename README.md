# Password Management API

A secure password management system developed using **ASP.NET Core 8 Web API**. The application provides centralized management of users, companies, credentials, devices, and platforms through a RESTful API and a web interface.

## Technologies

- **Language:** C#
- **Framework:** ASP.NET Core 8 Web API
- **Database:** Microsoft SQL Server
- **ORM:** Entity Framework Core (Code First)
- **Authentication:** JWT (JSON Web Token)
- **Password Hashing:** BCrypt
- **Frontend:** HTML, CSS, JavaScript

## Features

- User management
- Company management
- Credential management
- Device and platform management
- User-company access management
- Credential history tracking
- JWT-based authentication
- Role-based authorization
- Logging and activity tracking
- Web-based interface

## Project Structure

```text
SifreYonetimAPI/
├── Controllers/
├── Data/
├── Migrations/
├── Models/
├── Properties/
├── Services/
├── wwwroot/
├── Program.cs
├── appsettings.example.json
└── SifreYonetimAPI.csproj
```

## Getting Started

### Prerequisites

- .NET 8 SDK
- Microsoft SQL Server
- Visual Studio or Visual Studio Code

### Installation

1. Clone the repository:

   ```bash
   git clone YOUR_REPOSITORY_URL
   ```

2. Navigate to the project directory:

   ```bash
   cd SifreYonetimAPI
   ```

3. Create your local configuration file by copying the example:

   ```text
   appsettings.example.json
   ```

   Rename the copied file to `appsettings.json`.

4. Update the database connection string and configure your own encryption and JWT keys in `appsettings.json`.

5. Restore the project dependencies:

   ```bash
   dotnet restore
   ```

6. Apply database migrations:

   ```bash
   dotnet ef database update
   ```

7. Run the application:

   ```bash
   dotnet run
   ```

## Security

- Sensitive configuration files are excluded from version control.
- The repository does not contain real database credentials or secret keys.
- Developers must configure their own local connection strings and security keys.
- Password hashing and JWT-based authentication are used to improve application security.

## Development

This project was developed as part of an internship project at **Evant Teknoloji**.

It provided practical experience in RESTful API development, database management, authentication, authorization, and backend software development.

---

**Note:** This project is intended for educational and development purposes.