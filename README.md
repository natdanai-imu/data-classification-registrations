# Data Classification Registrations (DCR)

Monorepo for the **Data Classification Registrations (DCR)** system — built to support PDPA compliance and Data Governance workflows.

## Projects

| Folder | Description | Tech Stack |
| :--- | :--- | :--- |
| `data-classification-registration-web` | Frontend Web Application | Next.js 16, React 19, TypeScript, Ant Design 6, Tailwind CSS 4, Recharts |
| `data-classification-registration-api` | Backend REST API & Unit Tests | .NET 10 (ASP.NET Core), C# 13, MongoDB 8.0, EPPlus, ExcelDataReader |
| `data-classification-registration-batch-expire` | Expiration & Retention Batch Worker | .NET 10 Worker, Quartz.NET, MongoDB |
| `data-classification-registration-batch-noti` | Notification Email Batch Worker | .NET 10 Worker, Quartz.NET, MailKit, MongoDB |

## Local Development Setup

> **Note:** Production credentials and secrets have been sanitized from committed config files. Configure your local MongoDB, JWT, and SMTP settings via `appsettings.Development.json`, `appsettings.secrets.json`, or environment variables before running.

1. **Prerequisites:** .NET 10 SDK, Node.js 22+, MongoDB 8.0 (`127.0.0.1:27017`).
2. **Backend API:**
   ```bash
   cd data-classification-registration-api/api
   dotnet test ../api.Tests
   dotnet run --launch-profile http
   ```
3. **Frontend Web:**
   ```bash
   cd data-classification-registration-web
   npm install --legacy-peer-deps
   npm run dev
   ```
4. **Batch Workers:**
   ```bash
   dotnet test data-classification-registration-batch-expire/batch.Tests
   dotnet test data-classification-registration-batch-noti/tests/Batch.Noti.Tests/Batch.Noti.Tests.csproj
   ```
