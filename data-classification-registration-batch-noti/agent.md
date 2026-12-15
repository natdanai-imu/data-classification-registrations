# batch-noti — AI Agent Guide

A .NET 10 Worker Service that sends automated **Data Classification & Record (DCR)**
destruction notifications** via email. It runs as a scheduled batch job (Quartz
cron), polls MongoDB for records whose notification schedule has become due,
groups them by department, builds a per-department daily-digest email (HTML + plain
text), and sends it via SMTP. Failed sends are written to a Dead-Letter-Queue
(`failedNotifications` collection).

The service also **hot-reloads** its runtime configuration and cron schedule from
MongoDB (`batchnoticonfig` collection, doc `_id="NotiSettings"`) without restart.

---

## Project Layout
```batch-noti/
├─ .md.agent                          # This file — AI agent guide
├─ appsettings.json                  # Static config (Mongo, SMTP, health port)
├─ appsettings.secrets.json          # Secrets (NOT committed)
├─ appsettings.secrets.example.json  # Template for secrets
├─ batch.csproj                      # .NET 10 Worker SDK
├─ Program.cs                        # Host builder, DI, Quartz, health-check
├─ Config/Config.cs                  # Config classes + config provider + validators
├─ Jobs/BatNotiJob.cs                # Quartz IJob (disallow concurrent)
├─ Services/BatNotiService.cs        # Core business logic
├─ Services/EmailNotificationSender.cs # MailKit SMTP sender
├─ Services/SenderAccountResolver.cs # Dept → SMTP account resolution
├─ Services/BatchSummaryRenderer.cs  # Spectre.Console live UI
├─ Services/Templates/DailyDigestTemplate.cs # HTML/text email templates
├─ Repositories/DestructionsRepository.cs # MongoDB CRUD
├─ Repositories/FailedNotificationRepository.cs # DLQ operations
├─ Models/Entities/DataDestruction.cs
├─ Models/Entities/NotificationSchedule.cs
├─ Models/NotificationGroup.cs
├─ Models/NotificationMessage.cs
├─ Models/NotificationSendResult.cs
├─ Models/FailedNotification.cs
├─ Models/BatchRunState.cs
├─ Interfaces/IDestructionsRepository.cs
├─ Interfaces/IFailedNotificationRepository.cs
├─ Interfaces/INotificationSender.cs
├─ HealthChecks/HealthCheckHostedService.cs
├─ HealthChecks/MongoHealthCheck.cs
└─ tests/Batch.Noti.Tests/
```---

## Architecture
Producer-Consumer Pipeline:
```[Quartz Cron] → BatNotiJob → BatNotiService
                           → DestructionsRepository (MongoDB)
                           → EmailNotificationSender (SMTP)
                           → DailyDigestTemplate (HTML/Text)
                           → FailedNotificationRepository (DLQ)
```---

## Notification Pipeline Steps (BatNotiService.RunAsync)

1. **Load department tree** (`department_level` collection) — once, cached as L1 map
2. **Count statistics**: total destructions, expired count, expiring count (BeforeExpireDays window)
3. **Fetch pending notifications**: Find destructions with unsent schedules where `notificationDate <= now`, `isSent=false`, `isProcessing=false`
   - **NEW:** Also filters out schedules where `notificationDate > ExpireDate` (prevents notifying before expiry date)
   - Filters out destroyed records (from `deleted_destructions`)
   - Filters out statuses in `DestroyedStatuses`
4. **Claim candidates** (atomic update): Batch-update `isProcessing=true` via MongoDB ElemMatch filter
   - Concurrency: `ClaimConcurrency` (default 16)
   - Conflicts counted (another instance claimed them)
5. **Group by Department**: Resolve each destruction's department
6. **Build email**: Per-department DailyDigestTemplate (HTML + text)
7. **Send**: EmailNotificationSender groups by SMTP account, sends via MailKit
8. **Post-send**: Mark schedules `isSent=true` on success. On failure → revert `isProcessing=false` + write DLQ.

---

## Department Resolution (L1)
- Uses `department_level` collection (code, level, headCode)
- Traverses upward to find L1 department
- If dept field empty → uses MakerCode prefix matching (`MakerCodePrefixDepartments`)
- If no recipient mapping:
  - `GuardUnknownDepartment=true` → DLQ + mark as sent
  - `GuardUnknownDepartment=false` → uses `EmailSettings:DefaultTo`

---

## Configuration Sources
1. **Static** — `appsettings.json`: Mongo connection, SMTP accounts, collection names
2. **Secrets** — `appsettings.secrets.json`: SMTP passwords / env-var references
3. **Runtime (Mongo)** — `batchnoticonfig` collection, doc `_id="NotiSettings"`:
   - Hot-reloaded every 15 seconds (`ConfigReloadHostedService`)
   - Versioned: only reloads if `version` increments
   - Fields: CronExpression, BeforeExpireDays, ClaimConcurrency, DepartmentRecipients, MakerCodePrefixDepartments, GuardUnknownDepartment, DestroyedStatuses

### Critical NotiSettings Fields
|| Field | Default | Description ||---------|---------|-------------|| `CronExpression` | (required) | Quartz cron schedule || `BeforeExpireDays` | 15 | Window for "expiring soon" || `ClaimConcurrency` | 16 | Batch size for atomic schedule claiming || `GuardUnknownDepartment` | true | Send unmapped depts to DLQ || `DepartmentRecipients` | {} | Department name → email list || `MakerCodePrefixDepartments` | {} | MakerCode prefix → department || `DestroyedStatuses` | [] | Statuses to exclude || `TimeZoneId` | Asia/Bangkok | For RunId and Thai logs || `EnableConsoleUI` | true | Enable Spectre console UI ||

---

## Health Check
- HTTP listener on port 5081 (`/health` endpoint)
- Checks MongoDB connectivity via ping command
- Returns JSON: `{ service, version, status, timestamp, checks[] }`

---

## Testing
Tests in `tests/Batch.Noti.Tests/` require MongoDB on `localhost:27017`.
Tests are `SkippableFact` — auto-skip when Mongo unavailable.

|| Test File | Key Scenarios ||-----------|---------------|| `BatNotiServiceTests.cs` | Success flow, DLQ on failure, expired status, GuardUnknown true/false, MakerCode prefix || `DailyDigestTemplateTests.cs` | HTML/text generation, overdue/today/upcoming sections || `EmailNotificationSenderTests.cs` | SMTP flow, recipient/sender resolution, error handling || `SenderAccountResolverTests.cs` | Dept → SMTP mapping || `DestructionsRepositoryTests.cs` | Pending filter, destroyed exclusion, atomic claim, bulk status update || `CronReschedulerLogicTests.cs` | Cron change detection || `NotiConfigurationProviderTests.cs` | Config reload + validation || `NotiRuntimeConfigValidatorTests.cs` | Runtime config validation || `ConfigBindingProbeTests.cs` | Configuration binding ||

---

## Common Pitfalls & Gotchas
1. **Runtime config missing**: Exits at startup if `NotiSettings` not in Mongo. Insert first.
2. **Department tree**: Silently degrades if `department_level` missing (logs warning)
3. **SMTP secrets**: Never commit `appsettings.secrets.json`. Use env vars via `PasswordEnv`
4. **Concurrency**: `isProcessing` flag prevents race conditions (atomic ElemMatch update)
5. **DLQ write failure**: Logged but doesn't stop batch (main result already tracked)
6. **Console UI fallback**: Falls back to line logging when stdout redirected
7. **Time zone**: UTC internally, Asia/Bangkok for RunId and Thai logs

---

## AI Agent Quick Reference
- **Before any work**: Read this file first
- **Finding patterns**: Search `.md.agent` for keywords (e.g., "ClaimConcurrency")
- **Making changes**: Prefer `patch` over `write_file` for edits
- **Testing**: `dotnet test tests/Batch.Noti.Tests/` (requires MongoDB)
- **Config validation**: Check `NotiRuntimeConfigValidator.Validate()` in Config.cs

---

## AI Efficiency Tips (Token Saving)
1. Read `.md.agent` first — don't read every source file
2. When reading code, use `read_file` with `offset` and `limit` for partial reads
3. Use `patch` instead of `write_file` for small edits (saves tokens)
4. Avoid more than 3 parallel tool calls (rate limit safety)
5. For repeated workflows, save as a skill with `skill_manage`
6. `write_file` results include verified path — no need to re-read to confirm

---

## Relationship With batch-expire
|| Aspect | batch-noti | batch-expire ||--------|------------|--------------|| Role | Consumer (sends notifications) | Producer (creates destructions) || Source collection | `destructions` (read) | `registrations` (read) || Creates | Nothing (updates schedules) | `destructions` documents || Updates | `isSent`/`isProcessing` on schedules | `status` field (DS01→DS05→DS06) || Sends emails | Yes | No || Health port | 5081 | 5080 || Config collection | `batchnoticonfig` | `batchexpireconfig` || Config doc ID | `NotiSettings` | `BatchSettings` || Key calculation | Department resolution + grouping | ExpireCalculator date math || Parallelism | Atomic schedule claiming (16) | Producer-consumer Channel pipeline |