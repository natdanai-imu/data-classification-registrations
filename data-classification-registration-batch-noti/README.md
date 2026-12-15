# data-classification-registration-batch-noti (ApexOne-safe)

Notification batch service (DCR) — .NET 10 Worker + Quartz.NET + MongoDB + MailKit.
This is the **ApexOne-safe** build: the csproj sets `<UseAppHost>false</UseAppHost>`,
so **no unsigned `batch.exe` is ever built** — Trend Micro ApexOne flagged the apphost
on the corporate Windows machine ("Newly Encountered Program Detected"). The fix is
in the build artifact, not the code.

## Run on Windows (corporate machine)

1. Install .NET 10 Runtime (+ ASP.NET Core Runtime 10) if not present:
   https://dotnet.microsoft.com/download/dotnet/10.0
2. Double-click `run.bat` (or run from cmd: `run.bat`) — it checks the runtime
   then starts via the Microsoft-signed host:
   ```
   dotnet batch.dll
   ```
3. Never double-click a `batch.exe` — there is none anymore, and that is the point.

## Health check

- Listens on port **5081** (config `HealthCheck:Port` in appsettings.json).
- `HealthCheck:ListenerHost` default คือ `http://+` (รับจากทุก interface) →
  external monitor ตรวจได้จากเครื่องอื่นได้เลย.
- **Windows URL ACL:** `http://+` ต้องลงทะเบียน once ด้วย admin (ไม่งั้น listener ฟิว):
  ```cmd
  netsh http add urlacl url=http://+:5081/ user=Everyone
  ```
  ถ้าไม่มีสิทธิ์ admin ให้เปลี่ยน `ListenerHost` เป็น `http://localhost` (ตรวจเฉพาะ local)
  หรือ IP จริงของเครื่อง เช่น `http://192.168.x.x`.
- Endpoint: `GET http://<host>:5081/health` → `{"status":"Healthy"}` (หรือ `Unhealthy`)

## Production hardening (แนะนำ)

- ตั้ง `HealthCheck:ListenerHost` เป็น IP จริงของเครื่อง prod (ไม่ใช้ localhost) ถ้าไม่ได้รัน netsh.
- เพิ่ม external uptime monitor (Pingdom/UptimeRobot/Grafana) ชี้ที่ `/health` เพื่อแจ้งเตือนเมื่อ batch ตาย.
- `appsettings.secrets.json` มี SMTP password โชว์ชัด — อย่า commit; ใช้ env var หรือ secret manager ของ org.

## Config notes

- `appsettings.json` — Mongo connection, SMTP senders, Quartz schedule, UI messages.
  Point `MongoDbSettings:ConnectionString` at the org DB before deploying.
- **สำคัญ — รายการที่ถูกทำลายแล้ว:**
  เมื่อเอกสารถูกทำลายแล้ว ทีมจะเขียนลง collection `deleted_destructions`
  (แยกต่างหากจาก `destructions`) โดยเก็บฟิลด์ `destructionId` (string)
  ที่ชี้กลับไปหา `destructions._id` (ObjectId) ของรายการนั้น
  (ไม่ใช่ `_id` เดียวกัน — `deleted_destructions._id` เป็นของตัวเอง)
  ตัว batch-noti อ่าน `deleted_destructions` ทุกครั้งก่อนส่งอีเมล
  ดึงลิสต์ `destructionId` (แปลง string → ObjectId) ของพวกที่ทำลายแล้ว
  แล้วกรองรายการนั้นออกจากคิวแจ้งเตอน (ดู `DestructionsRepository.GetDestroyedIdsAsync`)
  - ตั้งชื่อ collection ได้ใน `MongoDbSettings:CollectionNames:DeletedDestructions`
    (default `"deleted_destructions"`)
  - ตั้งชื่อฟิลด์อ้างอิงได้ใน `MongoDbSettings:CollectionNames:DeletedDestructionRefField`
    (default `"destructionId"`)
  - หมายเหตุ: `NotiSettings:DestroyedStatuses` ยังคงทำงานเหมือนเดิม (กรองตาม
    `status` ถ้ายังมี) — แต่การกรองด้วย `deleted_destructions` เป็นกลไกหลัก
- `appsettings.secrets.json` — SMTP credentials, gitignored. Already included in this
  package; keep it out of git.
- Logs go to `logs/` (Serilog file sink).

## Deploy checklist

- [ ] .NET 10 runtime installed on target machine
- [ ] `appsettings.json` Mongo connection string = org DB
- [ ] `appsettings.secrets.json` present with valid SMTP creds
- [ ] Transfer via USB / corporate share — **not email** (email transfer escalates the AV risk)

## Verify no native executables

```bash
find . -type f \( -name "*.exe" -o -name "apphost" \)   # must print nothing
```

## Build & test (dev)

```bash
dotnet build -c Release          # 0 warnings / 0 errors, no apphost
dotnet test -c Release           # 31 passed / 3 skipped (skips need SMTP sink + TTY)
dotnet publish batch.csproj -c Release -o out   # DLL-only output
```
