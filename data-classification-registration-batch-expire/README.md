# DCR Batch-Expire — ApexOne-safe merged project

โปรเจคนี้ = โค้ดเวอร์ชันใหม่ล่าสุด (terminal UI, idempotent index init,
config-driven messages — commit 74f566a) ที่แก้ csproj แค่จุดเดียวเพื่อ
ให้ **ไม่ถูก Trend Micro ApexOne บล็อก** เหมือนเวอร์ชันเก่า

## สิ่งที่เปลี่ยนจากโปรเจคใหม่ (ต่างกันแค่นี้จุดเดียว)

`batch/batch.csproj` เพิ่มบรรทัด:

```xml
<UseAppHost>false</UseAppHost>
```

ผล: `dotnet build` / `dotnet publish` จะ**ไม่สร้าง batch.exe (native
apphost)** เลย — exe ที่ unsigned + hash ใหม่คือตัวที่ ApexOne ฟ้อง
"Newly Encountered Program Detected" เป็น ransomware (โดยเฉพาะถ้าไฟล์
ถูกส่งผ่าน email: Target: Download from email)

โค้ด logic ทั้งหมด (BatchExpireService, Quartz, Mongo, health check,
terminal UI) **เหมือนเดิม 100%** ไม่ได้แตะเลย

## วิธี build

```bash
cd batch
dotnet build -c Release        # framework-dependent, ไม่มี exe เกิด
# หรือ publish:
dotnet publish -c Release -o ../deploy
```

## วิธีรันบนเครื่ององค์กร (Windows)

ต้องมี .NET 10 Runtime + ASP.NET Core Runtime 10 ก่อน
(ตรวจ: `dotnet --list-runtimes`)

- ดับเบิลคลิก `run.bat` หรือ:
  ```
  dotnet batch.dll
  ```

## ตรวจสอบความปลอดภัยหลัง build

```bash
find bin -name "*.exe"    # ต้องไม่มีผลลัพธ์
```

## หมายเหตุ

- `appsettings.json` ชี้ Mongo ที่ `localhost:27017` — ถ้าองค์กรใช้
  เซิร์ฟเวอร์อื่น (เช่น 172.17.57.65 แบบเดิม) แก้ที่
  `MongoDbSettings:ConnectionString`
- `appsettings.secrets.json` ไม่อยู่ใน git (มี SMTP password) —
  สร้างจาก `appsettings.secrets.example.json` แล้วกรอกเอง
- ถ้า ApexOne ยังฟ้องตอนส่งไฟล์ผ่าน email → ส่งด้วย USB / shared drive
- ถ้าองค์กรตั้งนโยบายบล็อกแม้แต่ `dotnet batch.dll` → ให้ IT เพิ่ม
  exception ใน ApexOne Console
## รันไทม์คอนฟิกจาก MongoDB (runtime config)

batch ใช้ **MongoDB เป็น Source of Truth ตัวเดียว** สำหรับค่า config ที่แก้ได้
โดยไม่ต้อง restart — อ่านจาก Mongo collection **`batchexpireconfig`** (doc `_id = "BatchSettings"`)
แทนที่จะฝังในไฟล์ `appsettings.json` เหลือเฉพาะค่าที่จำเป็นอีก
connect (MongoDbSettings), Quartz.*, App.*, Messages, SMTP

- **ไม่มี fallback ไปไฟล์:** ค่า runtime ทั้งหมดต้องมาจาก Mongo เท่านั้น
  ถ้าเปิดขึ้นมาแล้ว config เอามาใช้ไม่ได้ (ยังไม่มี doc / อ่านไม่ได้ /
  validate ไม่ผ่าน) → **LogCritical + หยุด (fail fast)** — โปรดสร้าง doc
  config ก่อนครั้งแรก (ดูหัวข้อถัดไป)
- **โหลดซ้ำ:** poll ทุก ~15 วิ ตรวจดู `version` — ถ้าเปลี่ยน **และ validate ผ่าน**
  จะ reload config และ **reschedule Quartz trigger ให้เอง** (เปลี่ยน cron แล้ว
  batch ปรับตารางใหม่ทันที ดู log `Quartz trigger ... rescheduled`)
- **validate ก่อนใช้:** ถ้าค่าใหม่ไม่ถูก (cron ผิด, RetryCount เกินช่วง,
  BatchInsertSize ≤ 0, ...) → log error + **เก็บ config เดิมไว้** ไม่ reload
  ค่าผิด และ worker ไม่ล่ม
- **ค่าที่อยู่ใน Mongo (whitelist):** `CronExpression`, `ApprovedStatus`,
  `DestructionStatus`, `ExpiredStatus`, `OverdueStatus`, `RetryCount`,
  `RetryDelaySeconds`, `Polly.*`, `BatchInsertSize`,
  `ProgressRenderIntervalMs`, `ProgressBarWidth`, `EnableConsoleUI`,
  `NotificationSettings.*` — **ห้ามเก็บ secrets ใน Mongo**

### สร้าง doc (ครั้งเดียว ตอนติดตั้ง)

ไม่มีตัว seed อัตโนมัติ — ติดตั้งครั้งแรกต้องสร้าง doc จริงด้วยมือผ่าน Mongo
(Compass / mongosh / API) ลง DB ที่ `MongoDbSettings.DatabaseName` ชี้
(เช่น `Data_Classicification`):

```js
db.configs.insertOne({
  _id: "BatchSettings",
  version: 1,
  updatedAt: new Date(),
  data: {
    CronExpression: "0/30 * * * * ?",
    ApprovedStatus: "BU02",
    DestructionStatus: "Pending",
    ExpiredStatus: "Expired",
    OverdueStatus: "Overdue",
    RetryCount: 3,
    RetryDelaySeconds: 2,
    Polly: { UseJitter: true, BackoffType: "Exponential" },
    BatchInsertSize: 5000,
    ProgressRenderIntervalMs: 250,
    ProgressBarWidth: 40,
    EnableConsoleUI: true,
    NotificationSettings: {
      OverdueExpireDays: 7,
      NotificationOffsets: [-30, -15, -7, -1, 0, 7, 15, 30]
    }
  }
})
```

### เปลี่ยน config ระหว่างรัน

แก้ doc `batchexpireconfig` → `BatchSettings` → field ใน `data` ที่ต้องการ แล้ว
**เพิ่ม `version` ขึ้น 1** (ห้ามลดกลางคัน) — ภายใน ~15 วิ batch จะ
validate + reload ค่าให้เอง (ถ้า validate ไม่ผ่านจะเก็บค่าที่ถูกต้องเก่าไว้
พร้อม log error)

### สถาปัตยกรรม

```
appsettings.json                configs (MongoDB)  <-- Source of Truth (runtime)
(Infrastructure config)                │
  MongoDbSettings / Quartz / App / Messages ──► BatchConfigurationProvider
                                                (poll ~15s + Refresh()
                                                 flatten + version compare)
                                                      │
                                                      ▼
                                           IConfiguration / IOptionsMonitor<BatchSettings>
                                                      │
                                                      ▼
                                          BatchExpireService → Quartz job
                                          (cron เปลี่ยน → reschedule อัตโนมัติ)
```

- **reload ซ้อน:** `SemaphoreSlim` ภายใน provider กัน refresh พร้อมกัน — version ใหม่
  จะถูก apply ครั้งเดียว (lock ครอบทั้งรอบ fetch→validate→apply→OnReload)
- **version:** เพิ่มเท่านั้น → reload; เท่าเดิม → ข้าม; ลด → ignore
- **validation (ก่อน apply):** cron ถูกต้อง, RetryCount 0–10, RetryDelaySeconds ≥ 0,
  BatchInsertSize > 0, statuses ต้องไม่ว่าง, NotificationOffsets เป็นตัวเลข,
  OverdueExpireDays 0–365 — ไม่ผ่าน → log error + เก็บ config เดิม
- **logging ครอบ:** loaded / reloaded / version unchanged / validation failed /
  reload failed (Mongo down) / cron rescheduled (old→new)

### Integration test (optional)

รันได้เมื่อมี Mongo (ใช้ **throwaway collection** `configs_int_*` แล้ว drop ทิ้ง —
ไม่แตะ collection `batchexpireconfig` / doc จริง):

```bash
BATCH_MONGO_INTEGRATION=1 dotnet test batch.Tests/batch.Tests.csproj   --filter FullyQualifiedName~RuntimeConfigIntegrationTests
# conn string: env BATCH_MONGO_CONN หรือ fallback อ่านจาก batch/appsettings.json
```

ครอบ: version++ → reload ค่าจริงจาก Mongo, version ใหม่ไม่ valid → เก็บค่าของเก่า,
ไม่มี doc → Missing (ไม่ throw)



## Messages / UI templates เป็น constants (ไม่ใช่ config)

Log templates, error/status strings และ Console-UI templates/อักษร (spinner,
progress bar, summary box) ย้ายออกจาก `appsettings.json` `Messages:` → เป็น
constants ที่ `batch/Messages/` (`LogMessages.cs`, `ErrorMessages.cs`,
`UiMessages.cs`) — ไม่โหลดผ่าน configuration อีกต่อไป (ถอด binding `Messages`
และ POCO ออกจาก Config.cs). มีผลกับไฟล์: ExpireCalculator, BatchExpireJob,
MongoHealthCheck, BatchExpireService, BatchSummaryRenderer, Program.cs

## Integration test — Cron Reschedule (จุด 9)

`RuntimeConfigIntegrationTests` เพิ่ม `RealMongo_VersionBump_Cron_ReschedulesQuartzTrigger`:
version++ ใน Mongo จริง → provider เห็น cron ใหม่ → `CronReschedulerLogic`
อนุญาต → scheduler Quartz ตัวจริง (RAM job store) ถูก reschedule ผ่าน API เดียวกับ
`CronReschedulerHostedService` ใช้. รันด้วย `BATCH_MONGO_INTEGRATION=1`.

ยังเพิ่ม `CronReschedulerLogicTests.cs` (pure unit): `IsValidCron` + `NeedsReschedule`

## DB (runtime config) — revision

dev Mongo (runtime config collection `batchexpireconfig`, doc `_id=BatchSettings`) ได้รับ
การอัปเดตรอบนี้: `version 4→5`, refresh `updatedAt`, คง `updatedBy` ไว้ — ตาม
policy "version bump = trigger reload" (doc มีครบ `version/updatedAt/updatedBy/data`)


## Notification Layer (design spec v1 §8-§11)

- `INotificationSender` (batch/Interfaces) — provider abstraction: batch ไม่รู้ว่าปลายทางคืออะไร
- `LogNotificationSender` (provider = "log") — default; log อย่างเดียว ใช้ได้ทันทีไม่ต้องตั้ง SMTP
- `EmailNotificationSender` (provider = "email") — SMTP จริง (System.Net.Mail);
  เปิดใช้งานเฉพาะเมื่อมี config `SMTP:Host` (username/password จาก environment/Secret Manager
  ตาม spec §11 — ห้ามใน Mongo/appsettings)
- `NotificationService` — โหลด template จากไฟล์ (Templates/), เลือก sender ตาม
  message.Provider → config `Notification:DefaultProvider` → fallback ตัวแรกที่พร้อม,
  retry ตาม `Notification:RetryCount`, log สำเร็จ/ล้มเหลว (ระบบไม่หยุด)
- `Templates/` — ExpireNotification.html, OverdueNotification.html (เก็บเป็นไฟล์ก่อน;
  ย้ายเข้า Mongo เมื่อ template คงที่ ตาม spec §10/§Phase5)
- Config section `Notification` (optional — ค่า default อยู่ในโค้ด): DefaultProvider=log,
  TimeoutSeconds=30, RetryCount=0, TemplatesPath=Templates
- **สถานะ**: ยังไม่มี caller/job ที่เรียก NotificationService จริง — รอการกำหนด
  recipient/sender จากทีม (สอดคล้องกับ spec ที่ให้รอมาตรฐานทีม ไม่ design เอง);
  ตัว layer พร้อมใช้งานผ่าน DI แล้ว (registered: NotificationService, Log, Email)
