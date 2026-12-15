# batch-expire — AI Agent Guide

## Overview
A .NET 10 ASP.NET Core hosted worker service that forms the **write-path** of the
Data Classification & Record (DCR) destruction lifecycle.  It periodically
(Quartz cron) scans the `registrations` collection for approved records,
computes their **expiry date** from retention + destruction periods, and inserts
new `DataDestruction` documents into the `destructions` collection.  It also
transitions existing destructions through status changes: **Pending → Expired → Overdue**.

batch-expire is the **producer** (creates destruction records); batch-noti is the
**consumer** (sends notification emails based on those records).

Runtime configuration and cron schedule are hot-reloaded from MongoDB
(`batchexpireconfig` collection, doc `_id="BatchSettings"`) without restart.

---

## Project Layout (source only — excludes `bin/`, `obj/`, `.git/`)

```
batch-expire/
├─ README.md                        # Project documentation
├─ .gitattributes
├─ .gitignore
│
├─ batch/                           # Main application project
│  ├─ appsettings.json             # Static config (Mongo connection, health port, parallelism)
│  ├─ appsettings.Development.json  # Dev-only overrides
│  ├─ appsettings.secrets.example.json # Template for secrets
│  ├─ appsettings.secrets.json      # Actual secrets (NOT committed)
│  ├─ batch.csproj                  # .NET 10 ASP.NET Core SDK
│  ├─ Program.cs                    # Host builder, DI, Quartz, health-check
│  │
│  ├─ Config/
│  │  └─ Config.cs                 # Config classes + config provider + validators
│  │
│  ├─ Jobs/
│  │  └─ BatchExpireJob.cs         # Quartz IJob wrapper (disallow concurrent)
│  │
│  ├─ Services/
│  │  ├─ BatchExpireService.cs     # Core business logic
│  │  └─ ExpireCalculator.cs       # Expiry date formula
│  │
│  ├─ Repositories/
│  │  ├─ DataRegistrationRepository.cs # Streaming reader for registrations
│  │  └─ DataDestructionRepository.cs  # Bulk inserter + status updater
│  │
│  ├─ Models/
│  │  └─ Entities/
│  │     ├─ DataRegistration.cs     # MongoDB entity (source records)
│  │     └─ DataDestruction.cs      # MongoDB entity (generated records)
│  │  ├─ NotificationSchedule.cs
│  │
│  ├─ Interfaces/
│  │  ├─ IBatchExpireService.cs
│  │  ├─ IDataRegistrationRepository.cs
│  │  └─ IDataDestructionRepository.cs
│  │
│  └─ HealthChecks/
│     └─ MongoHealthCheck.cs       # MongoDB ping health check
│
├─ batch.Tests/                     # Test project
│  └─ (test files — see README.md)
```

---

## Architecture

```
┌─────────────────────────────────────────────────┐
│           Program.cs (Web Host Builder)         │
│  - Load appsettings + secrets                       │
│  - Connect to MongoDB (runtime config provider)    │
│  - Register DI, Health Checks, Quartz            │
│  - Validate config + start workers                │
│  - Health Check HTTP endpoint (port 5080)         │
│  - DEBUG logging of runtime config values        │
└──────────────┬──────────────────────────────────┘
               │
    ┌──────────▼─────────────────────┐  ┌──────────────────────┐
    │  BatchExpireJob (Quartz)       │  │ MongoHealthCheck     │
    │  [DisallowConcurrentExecution] │  │  (HTTP /health)      │
    └──────────┬─────────────────────┘  └──────────────────────┘
               │
    ┌──────────▼────────────────────────┐
    │    BatchExpireService               │
    │  ProcessExpireAsync()               │
    │  ├── 1. UpdateDestructionStatuses   │ (parallel with step 2)
    │  │    - Pending→Expired (expireDate <= now)
    │  │    - Expired→Overdue (expireDate <= now - OverdueDays)
    │  │
    │  ├── 2. LoadDepartmentMap           │ (from department_level collection)
    │  │
    │  ├── 3. Stream Approved Registrations
    │  │    └── Create DataDestruction:
    │  │        - Calculate ExpireDate
    │  │        - Build NotificationSchedule[]
    │  │        - Resolve LineManager (L1)
    │  │
    │  └── 4. Producer-Consumer Pipeline:
    │        Channel → N Consumer Tasks → BulkInsertSafeAsync
    │        - Chunk size: ParallelInsertChunkSize (2000)
    │        - Consumers: ParallelInsertConsumers (8)
    │        - Buffer: ParallelInsertBuffer (20000)
    └─────────────────────────────────────┘
               │
    ┌──────────▼────────────────────┐  ┌──────────────────────┐
    │ DataRegistrationRepository     │  │ DataDestructionRepo  │
    │ StreamValidApprovedRegs()      │  │ BulkInsertSafe()     │
    │ GetValidApprovedCount()        │  │ UpdateStatusByDate() │
    └────────────────────────────────┘  └──────────────────────┘
               │                              │
    ┌──────────▼───────────────────────────────▼──────────┐
    │              ExpireCalculator                         │
    │  Calculate(docDate, retentionHard, retentionElec,    │
    │             destructionHardMonths, destructionElecMonths)│
    └───────────────────────────────────────────────────────┘
```

---

## Core Algorithm: ExpireCalculator

**ไฟล์:** `batch/Services/ExpireCalculator.cs`

### วิธีคำนวณวันหมดอายุ (The Heart of the System)

```csharp
public DateTime Calculate(
    DateTime documentDate,
    int retentionPeriodHardCopy,
    int retentionPeriodElectronic,
    int? destructionPeriodHardMonths,
    int? destructionPeriodElecMonths)
```

### ขั้นตอนการคำนวน (5 Steps)

**ขั้นตอนที่ 1: แปลงเป็นเวลาท้องถิ่น**
```
localDocDate = documentDate.Kind == UTC ? documentDate.ToLocalTime() : documentDate
```

**ขั้นตอนที่ 2: คำนวน Hard Copy Expiry (ถ้ามี)**
```
เงื่อนไข: retentionPeriodHardCopy > 0 และ destructionPeriodHardMonths > 0
expireHardDate = localDocDate.AddMonths(retentionPeriodHardCopy)
snapToFirstDay = new DateTime(expireHardDate.Year, expireHardDate.Month, 1)  ← จับเป็นวันแรกของเดือน
expireHard = snapToFirstDay.AddMonths(destructionPeriodHardMonths)            ← เพิ่ม destruction period
```

**ขั้นตอนที่ 3: คำนวน Electronic Expiry (ถ้ามี)**
```
เงื่อนไข: retentionPeriodElectronic > 0 และ destructionPeriodElecMonths > 0
expireElecDate = localDocDate.AddMonths(retentionPeriodElectronic)
snapToFirstDay = new DateTime(expireElecDate.Year, expireElecDate.Month, 1) ← จับเป็นวันแรกของเดือน
expireElec = snapToFirstDay.AddMonths(destructionPeriodElecMonths)           ← เพิ่ม destruction period
```

**ขั้นตอนที่ 4: เลือกวันที่ใหญ่ที่สุด**
```
ถ้ามีทั้งสองประเภท → result = Max(expireHard, expireElec)
ถ้ามีเฉพาะ Hard Copy → result = expireHard
ถ้ามีเฉพาะ Electronic → result = expireElec
ถ้าไม่มีเลย → throw "RetentionPeriod must be greater than zero"
```

**ขั้นตอนที่ 5: แปลงกลับเป็น UTC**
```
result = result.Kind == Local ? result.ToUniversalTime() : result
```

### ตัวอย่างการคำนวนจริง

**กรณี A: Hard Copy only**
- DocumentDate: 15/ม.ค./2026
- RetentionPeriodHardCopy: 5 เดือน
- DestructionPeriodHardMonths: 2 เดือน

```
localDocDate = 15/1/2026
expireHardDate = 15/1/2026 + 5mo = 15/6/2026
snapToFirstDay = 1/6/2026
expireHard = 1/6/2026 + 2mo = 1/8/2026  ← วันหมดอายุ
```

**กรณี B: Both (choose max)**
- DocumentDate: 15/ม.ค./2026
- RetentionPeriodHardCopy: 5 months → expireHard = 1/8/2026
- RetentionPeriodElectronic: 3 months, DestructionPeriodElecMonths: 2 months

```
expireElecDate = 15/1/2026 + 3mo = 15/4/2026
snapToFirstDay = 1/4/2026
expireElec = 1/4/2026 + 2mo = 1/6/2026
result = Max(1/8/2026, 1/6/2026) = 1/8/2026
```

---

## Notification Schedule Building

**ไฟล์:** `batch/Services/BatchExpireService.cs` (BuildSchedule method)

```csharp
private List<NotificationSchedule> BuildSchedule(DateTime expireDate)
{
    // ใช้ config NotificationSettings.NotificationOffsets (เช่น [-30, -14, -7, 0])
    // Each offset generates one notification schedule
    
    return _batchSettings.NotificationSettings.NotificationOffsets
        .Distinct()  // ลบค่าซ้ำ
        .Select(offset => new NotificationSchedule
        {
            NotificationDate = expireDate.AddDays(offset),
            OffsetDays = offset
        })
        .OrderBy(x => x.NotificationDate)
        .ToList();
}
```

**ตัวอย่าง:**
- ExpireDate: 1/7/2026
- NotificationOffsets: [-30, -14, -7, 0]

```
1. NotificationDate: 1/6/2026, OffsetDays: -30  (ก่อน 30 วัน)
2. NotificationDate: 6/23/2026, OffsetDays: -14  (ก่อน 14 วัน)
3. NotificationDate: 6/30/2026, OffsetDays:  -7  (ก่อน 7 วัน)
4. NotificationDate: 1/7/2026, OffsetDays:   0  (วันหมดอายุ)
```

---

## Status Transitions

**ไฟล์:** `batch/Services/BatchExpireService.cs` (UpdateDestructionStatusesAsync method)

```
ขั้นตอนที่ 1: Pending → Expired
เงื่อนไข: Status == "DS01" (default status) และ ExpireDate <= วันนี้
→ อัปเดตเป็น Status = "DS05", ValidateStatus = "DS05"

ขั้นตอนที่ 2: Expired → Overdue
เงื่อนไข: Status == "DS05" และ ExpireDate <= วันนี้ - OverdueExpireDays (7)
→ อัปเดตเป็น Status = "DS06", ValidateStatus ยังคงเป็น "DS05"
```

### การอัปเดต (UpdateStatusByExpireDateAsync)
ใช้ MongoDB `UpdateManyAsync` พร้อม filter:
- `Status == currentStatus` (เช่น "DS01")
- `ExpireDate <= cutoff` (เช่น DateTime.UtcNow หรือ DateTime.UtcNow.AddDays(-7))

---

## Department Resolution (L1)

ใช้ `department_level` collection ใน MongoDB:
- Fields: `code`, `level` (L1, L2, ...), `headCode`/`parentCode`
- Traverses upward จนถึง L1 เพื่อกำหนด `LineManager` field ใน DataDestruction

```csharp
private string? ResolveL1(string? department)
{
    var current = department.Trim();
    var safety = 10;  // ป้องกัน infinite loop
    
    while (!string.IsNullOrEmpty(current) && safety-- > 0)
    {
        if (!_departmentMap.TryGetValue(current, out var node)) break;
        if (node.Level == "L1" || string.IsNullOrEmpty(node.Head))
            return node.Code;
        current = node.Head;
    }
    return department.Trim();  // fallback
}
```

---

## Data Entities

### DataRegistration (MongoDB — `registrations` collection)
| Field | Type | Description |
|-------|------|-------------|
| `validateStatus` | string | Must be "Approved" to be processed |
| `documentDate` | DateTime | Required |
| `retentionPeriodHardCopy` | int | Retention in months (Hard Copy) |
| `retentionPeriodElectronic` | int | Retention in months (Electronic) |
| `destructionPeriodHardMonths` | int? | Destruction period after retention (Hard Copy) |
| `destructionPeriodElecMonths` | int? | Destruction period after retention (Electronic) |
| `documentName` | string | Document name |
| `department` | string | Department code |
| `makerCode` | string? | Maker code (e.g., "ITL2-062") |
| `makerName` | string | Maker name |
| `documentType` | string? | Document type |
| `ropaId` | string? | ROPA identifier |

### DataDestruction (MongoDB — `destructions` collection)
| Field | Type | Description |
|-------|------|-------------|
| `registrationId` | ObjectId | FK to DataRegistration |
| `expireDate` | DateTime | Calculated by ExpireCalculator |
| `createdAt` | DateTime | Set to now during creation |
| `updatedAt` | DateTime | Set to now during creation |
| `status` | string | Initial = DestructionStatus ("DS01") |
| `validateStatus` | string? | Set to "DS05" during expire transition |
| `notificationSchedules` | List<> | Built from NotificationOffsets |
| `documentName` | string | Copied from registration |
| `department` | string | Copied from registration |
| `lineManager` | string? | Resolved via L1 department tree |
| `makerCode/name` | - | Copied from registration |
| `documentType` | string? | Copied from registration |
| `ropaId` | string? | Copied from registration |
| `destructionPeriodHardMonths/ElecMonths` | int? | Copied from registration |

### Registration Filter (GetValidApprovedFilter)
```javascript
{
  validateStatus: "Approved",
  documentDate: { $type: "date" },
  $or: [
    {
      retentionPeriodHardCopy: { $gt: 0 },
      destructionPeriodHardMonths: { $gt: 0 }
    },
    {
      retentionPeriodElectronic: { $gt: 0 },
      destructionPeriodElecMonths: { $gt: 0 }
    }
  ]
}
```

---

## Configuration Sources (in order of precedence)

1. **Static** — `batch/appsettings.json`: Mongo connection, collection names, health port.
2. **Secrets** — `batch/appsettings.secrets.json`: Mongo password.
3. **Runtime (Mongo)** — `batchexpireconfig` collection, doc `_id="BatchSettings"`:
   - All business settings (cron, status values, parallelism, notification offsets).
   - Hot-reloaded every 15 seconds via `ConfigReloadHostedService`.
   - Versioned: only applies if `version` field increments.

### Critical BatchSettings Fields
| Field | Default | Description |
|-------|---------|-------------|
| `CronExpression` | (required) | Quartz cron schedule |
| `ApprovedStatus` | (required) | Registration status to include |
| `DestructionStatus` | (required) | Initial status for new destructions |
| `ExpiredStatus` | (required) | Status after expiry |
| `OverdueStatus` | (required) | Status after overdue period |
| `RetryCount` | 3 | Polly retry count |
| `RetryDelaySeconds` | 5 | Retry delay |
| `BatchInsertSize` | 5000 | Chunk size for bulk insert |
| `ParallelInsertConsumers` | 8 | Number of parallel consumer tasks |
| `ParallelInsertChunkSize` | 2000 | Items per consumer chunk |
| `ParallelInsertBuffer` | 20000 | Channel buffer size |
| `NotificationOffsets` | [] | Days before/after expiry for notifications |
| `OverdueExpireDays` | (varies) | Days after expiry for overdue status |

---

## Dependencies (NuGet)
| Package | Usage |
|---------|-------|
| `MongoDB.Driver` | MongoDB access |
| `Quartz` + `Quartz.Extensions.Hosting` | Cron scheduling |
| `Serilog` | Logging |
| `Polly.Core` | Retry policies for Mongo operations |
| `Microsoft.AspNetCore.App` (shared) | Health checks, DI, hosting |
| `Microsoft.Extensions.*` | Configuration, Options, HealthChecks |

---

## Running

### Build
```bash
# From project root (C:\Users\O969022\Documents\edit DCR\data-classification-registration-batch-expire)
dotnet build batch/batch.csproj
```

### Run (development)
```bash
dotnet run --project batch/batch.csproj --env Development
```

Requires:
- MongoDB running and reachable via connection string in `batch/appsettings.json`.
- `batch/appsettings.secrets.json` with connection secrets.
- `batchexpireconfig` collection with `BatchSettings` document in Mongo before startup.
- Runtime config must contain: `CronExpression`, `ApprovedStatus`, `DestructionStatus`, `ExpiredStatus`, `OverdueStatus`.

### Health Check Endpoint
```bash
curl http://localhost:5080/health
```
Returns JSON: `{ service, version, status, timestamp, checks[] }`

### DEBUG Logging
The Program.cs includes explicit DEBUG logging of runtime config values to help verify hot-reload is working correctly.

---

## Common Pitfalls & Gotchas

1. **Runtime config missing in Mongo:** The service will exit at startup if it cannot load `BatchSettings` from `batchexpireconfig`. Ensure the document exists before starting.

2. **No eligible registrations:** Service logs "No approved/eligible registrations to process" and exits the run silently. Check registration `validateStatus` and retention/destruction period values.

3. **Department tree loading failure:** If `department_level` collection is missing, `lineManager` will fall back to the original department code (logs a warning).

4. **Duplicate destructions:** `BulkInsertSafeAsync` uses `IsOrdered=false` which silently skips duplicate `registrationId` entries (unique index). Rejected count is tracked but not fatal.

5. **Cron schedule changes:** The `CronReschedulerHostedService` polls every 15 seconds and dynamically updates the Quartz trigger. Invalid cron expressions are logged as warnings.

6. **Parallel insert configuration:**
   - `ParallelInsertConsumers` × `ParallelInsertChunkSize` = effective throughput
   - `ParallelInsertBuffer` must be >= chunk size × consumers for optimal performance
   - Default: 8 consumers × 2000 chunk = 16,000 concurrent items with 20,000 buffer

7. **Time zone handling:** Document dates are converted to local time for expiry calculation, then back to UTC. All stored dates are in UTC.

8. **Status transition ordering:** Pending→Expired runs first, then Expired→Overdue. Both can batch update multiple records in a single MongoDB operation.

9. **DEBUG logging in Program.cs:** The service logs DEBUG messages showing the cron expression, provider version, and reload status to help diagnose config hot-reload issues.

---

## Quick Reference — File Paths

```
Project root: C:\Users\O969022\Documents\edit DCR\data-classification-registration-batch-expire
Source:        batch/
Tests:         batch.Tests/
Config:        batch/appsettings.json, batch/appsettings.secrets.json
```

### Where to find what
| Concern | File(s) |
|---------|---------|
| Main entry point | `batch/Program.cs` |
| Quartz job | `batch/Jobs/BatchExpireJob.cs` |
| Core expiry logic | `batch/Services/BatchExpireService.cs` |
| Expiry calculation | `batch/Services/ExpireCalculator.cs` |
| Registration repository | `batch/Repositories/DataRegistrationRepository.cs` |
| Destruction repository | `batch/Repositories/DataDestructionRepository.cs` |
| Config classes | `batch/Config/Config.cs` |
| MongoDB entities | `batch/Models/Entities/` |
| Health check | `batch/HealthChecks/MongoHealthCheck.cs` |
| Runtime config validator | `batch/Config/Config.cs` (RuntimeConfigValidator) |
| Cron rescheduler | `batch/Config/Config.cs` (CronReschedulerHostedService) |
| Tests | `batch.Tests/` |

---

## Relationship With batch-noti

| Aspect | batch-expire (this) | batch-noti |
|--------|---------------------|------------|
| Role | Producer (creates destructions) | Consumer (sends notifications) |
| Source collection | `registrations` (read) | `destructions` (read) |
| Creates | `destructions` documents | (none — reads & updates) |
| Updates | `status` field (DS01→DS05→DS06) | `isSent`/`isProcessing` on schedules |
| Sends emails | ❌ | ✅ |
| Health port | 5080 | 5081 |
| Config collection | `batchexpireconfig` | `batchnoticonfig` |
| Config doc ID | `BatchSettings` | `NotiSettings` |
| Key calculation | `ExpireCalculator.Calculate()` | Department resolution + grouping |
| Parallelism | Producer-consumer Channel pipeline (8 consumers) | Atomic schedule claiming (ClaimConcurrency=16) |