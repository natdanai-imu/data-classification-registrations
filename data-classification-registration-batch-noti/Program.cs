using batch.HealthChecks;
using batch.Interfaces;
using batch.Jobs;
using batch.Models;
using batch.Config;
using batch.Repositories;
using batch.Services;
using batch.Services.Templates;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using Quartz;
using Serilog;


Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

var builder = Host.CreateApplicationBuilder(args);

try
{
    builder.Configuration.AddJsonFile(
        "appsettings.secrets.json",
        optional: true,
        reloadOnChange: true);

    builder.Configuration.AddEnvironmentVariables();

    var mongoBoot = builder.Configuration
        .GetSection("MongoDbSettings")
        .Get<MongoDbSettings>();

    if (mongoBoot is null)
    {
        Log.Fatal(
            "MongoDbSettings missing from appsettings.json — Mongo is the " +
            "source of truth for runtime config. Stopping.");
        return 1;
    }

    var cfgClientSettings =
        MongoClientSettings.FromConnectionString(mongoBoot.ConnectionString);
    cfgClientSettings.UseTls = mongoBoot.UseTls;

    var cfgClient = new MongoClient(cfgClientSettings);
    var cfgDb = cfgClient.GetDatabase(mongoBoot.DatabaseName);
    var configs = cfgDb.GetCollection<BsonDocument>("batchnoticonfig");

    var runtimeConfigProvider =
        new NotiConfigurationProvider(configs, "NotiSettings");



    ((IConfigurationBuilder)builder.Configuration).Add(
        new NotiConfigurationSource
        {
            Configs = configs,
            Section = "NotiSettings",
            Provider = runtimeConfigProvider
        });


    builder.Services.AddSingleton(runtimeConfigProvider);
    builder.Services.AddHostedService<ConfigReloadHostedService>();
    builder.Services.AddHostedService<CronReschedulerHostedService>();


    const int startupAttempts = 3;
    for (var attempt = 1; attempt <= startupAttempts; attempt++)
    {
        var result = runtimeConfigProvider.Refresh();
        if (result is ConfigRefreshResult.Reloaded or ConfigRefreshResult.NoChange)
            break;

        Log.Warning(
            "Runtime config not ready (attempt {Attempt}/{Max}): {Status} — {Message}",
            attempt, startupAttempts, result, runtimeConfigProvider.StatusMessage);

        if (attempt < startupAttempts)
            await Task.Delay(TimeSpan.FromSeconds(2));
    }

    if (runtimeConfigProvider.LastResult is not
        (ConfigRefreshResult.Reloaded or ConfigRefreshResult.NoChange))
    {
        Log.Fatal(
            new MessagesOptions().ConfigUnavailableFatal
                .Replace("{Status}", runtimeConfigProvider.LastResult.ToString())
                .Replace("{Message}", runtimeConfigProvider.StatusMessage ?? ""));
        return 1;
    }

    Log.Information(
        new MessagesOptions().ConfigReloaded,
        runtimeConfigProvider.LastVersion);

    var serilogMongo = builder.Configuration
        .GetSection("MongoDbSettings")
        .Get<MongoDbSettings>();

    var serilogConfig = new LoggerConfiguration()
        .ReadFrom.Configuration(builder.Configuration);

    if (serilogMongo is { Logging.TtlDays: > 0 }
        && !string.IsNullOrWhiteSpace(serilogMongo.ConnectionString))
    {
        var clientSettings =
            MongoClientSettings.FromConnectionString(
                serilogMongo.ConnectionString);

        clientSettings.UseTls = serilogMongo.UseTls;

        var db =
            new MongoClient(clientSettings)
                .GetDatabase(serilogMongo.DatabaseName);

        serilogConfig.WriteTo.MongoDBBson(cfg =>
        {
            cfg.SetMongoDatabase(db);
            cfg.SetCollectionName(serilogMongo.Logging.CollectionName);
            cfg.SetExpireTTL(TimeSpan.FromDays(serilogMongo.Logging.TtlDays));
        });
    }

    Log.Logger = serilogConfig.CreateLogger();

    builder.Logging.ClearProviders();
    builder.Logging.AddSerilog(dispose: true);

    #region OPTIONS

    builder.Services
        .AddOptions<MongoDbSettings>()
        .Bind(builder.Configuration.GetSection("MongoDbSettings"))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    builder.Services
        .AddOptions<NotiSettings>()
        .Bind(builder.Configuration.GetSection("NotiSettings"))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    builder.Services
        .AddOptions<EmailSettings>()
        .Bind(builder.Configuration.GetSection("EmailSettings"))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    builder.Services
        .AddOptions<MessagesOptions>()
        .Bind(builder.Configuration.GetSection("Messages"))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    builder.Services
        .AddOptions<HealthCheckSettings>()
        .Bind(builder.Configuration.GetSection("MongoDbSettings:HealthCheck"))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    #endregion

    #region MONGO CLIENT


    BsonSerializer.RegisterSerializer(
        new DateTimeSerializer(
            DateTimeKind.Utc, BsonType.DateTime));

    builder.Services.AddSingleton<IMongoClient>(sp =>
    {
        var mongoSettings =
            sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;

        var clientSettings =
            MongoClientSettings.FromConnectionString(
                mongoSettings.ConnectionString);

        clientSettings.UseTls = mongoSettings.UseTls;
        clientSettings.RetryReads = mongoSettings.Connection.RetryReads;
        clientSettings.RetryWrites = mongoSettings.Connection.RetryWrites;
        clientSettings.MaxConnectionPoolSize = mongoSettings.MaxPoolSize;
        clientSettings.ServerSelectionTimeout =
            TimeSpan.FromSeconds(
                mongoSettings.Connection.ServerSelectionTimeoutSeconds);

        return new MongoClient(clientSettings);
    });

    builder.Services.AddSingleton<IMongoDatabase>(sp =>
    {
        var mongoSettings =
            sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
        var client = sp.GetRequiredService<IMongoClient>();
        return client.GetDatabase(mongoSettings.DatabaseName);
    });

    #endregion

    #region DEPENDENCY INJECTION

    builder.Services.AddScoped<IDestructionsRepository, DestructionsRepository>();
    builder.Services.AddScoped<IFailedNotificationRepository, FailedNotificationRepository>();
    builder.Services.AddSingleton<DailyDigestTemplate>();
    builder.Services.AddScoped<INotificationSender, EmailNotificationSender>();
    builder.Services.AddScoped<BatNotiService>();
    builder.Services.AddSingleton<BatchRunState>();
    builder.Services.AddSingleton<BatchSummaryRenderer>();

    #endregion

    #region HEALTH CHECKS

    var hcSettings = builder.Configuration
        .GetSection("MongoDbSettings:HealthCheck")
        .Get<HealthCheckSettings>()!;

    builder.Services
        .AddHealthChecks()
        .AddCheck<batch.HealthChecks.MongoHealthCheck>(
            hcSettings.Name,
            tags: [hcSettings.Tag]);

    var healthCheckPort =
        builder.Configuration.GetValue<int?>(
            "HealthCheck:Port")
        ?? throw new InvalidOperationException(
            builder.Configuration.GetSection("Messages")
                .Get<MessagesOptions>()!.HcPortRequired);

    builder.Services.AddHostedService(sp =>
    {
        var healthCheckService =
            sp.GetRequiredService<HealthCheckService>();
        var logger =
            sp.GetRequiredService<ILogger<batch.HealthChecks.HealthCheckHostedService>>();
        var messages =
            sp.GetRequiredService<IOptions<MessagesOptions>>();
        var hcSettingsOptions =
            sp.GetRequiredService<IOptions<HealthCheckSettings>>();
        return new batch.HealthChecks.HealthCheckHostedService(
            healthCheckService, logger, healthCheckPort, hcSettingsOptions, messages);
    });

    #endregion

    #region QUARTZ

    var notiSettings = builder.Configuration
        .GetSection("NotiSettings")
        .Get<NotiSettings>()!;

    builder.Services.AddQuartz(q =>
    {
        var jobKey = new JobKey(nameof(BatNotiJob));

        q.AddJob<BatNotiJob>(opts =>
        {
            opts.WithIdentity(jobKey);
        });

        var cron =
            builder.Configuration["NotiSettings:CronExpression"]
            ?? throw new InvalidOperationException(
                builder.Configuration.GetSection("Messages")
                    .Get<MessagesOptions>()!.CronRequired);

        q.AddTrigger(trigger => trigger
            .ForJob(jobKey)
            .WithIdentity(notiSettings.Quartz.TriggerIdentity)
            .WithCronSchedule(
                cron,
                x => x.WithMisfireHandlingInstructionDoNothing()));
    });

    builder.Services.AddQuartzHostedService(options =>
    {
        options.WaitForJobsToComplete = notiSettings.Quartz.WaitForJobsToComplete;
    });

    #endregion

    #region INDEXES

    var host = builder.Build();

    try
    {
        var mongoClient = host.Services.GetRequiredService<IMongoClient>();
        var mongoSettings = host.Services.GetRequiredService<IOptions<MongoDbSettings>>().Value;
        var msg = host.Services.GetRequiredService<IOptions<MessagesOptions>>().Value;
        var indexLogger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("IndexInit");

        var db = mongoClient.GetDatabase(mongoSettings.DatabaseName);
        var coll = mongoSettings.CollectionNames;
        var idx = mongoSettings.Indexes;

        var destructions = db.GetCollection<BsonDocument>(coll.Destructions);
        var notificationSender = db.GetCollection<BsonDocument>(coll.NotificationSender);

        var expireDateIndex = new CreateIndexModel<BsonDocument>(
            new BsonDocument(idx.ExpireDateField, 1),
            new CreateIndexOptions { Name = idx.Names.ExpireDate, Background = idx.CreateInBackground });

        var notiDateIndex = new CreateIndexModel<BsonDocument>(
            new BsonDocument(idx.NotiScheduleField, 1),
            new CreateIndexOptions { Name = idx.Names.NotiDate, Background = idx.CreateInBackground });

        var createdAtIndex = new CreateIndexModel<BsonDocument>(
            new BsonDocument(idx.CreatedAtField, -1),
            new CreateIndexOptions { Name = idx.Names.CreatedAt, Background = idx.CreateInBackground });

        var statusNotiDateIndex = new CreateIndexModel<BsonDocument>(
            new BsonDocument
            {
                [idx.StatusField] = 1,
                [idx.NotiScheduleField] = 1
            },
            new CreateIndexOptions { Name = idx.Names.StatusNotiDate, Background = idx.CreateInBackground });

        await Task.WhenAll(
            destructions.Indexes.CreateOneAsync(expireDateIndex),
            destructions.Indexes.CreateOneAsync(notiDateIndex),
            destructions.Indexes.CreateOneAsync(statusNotiDateIndex),
            notificationSender.Indexes.CreateOneAsync(createdAtIndex));

        indexLogger.LogInformation("{Msg}", msg.IndexInitSuccess);
    }
    catch (Exception ex)
    {
        var indexLogger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("IndexInit");
        var msg = host.Services.GetRequiredService<IOptions<MessagesOptions>>().Value;
        indexLogger.LogWarning(ex, "{Msg}", msg.IndexInitFailed);
    }

    #endregion

    #region TERMINAL UI — LIVE STATUS LOOP

    try
    {
        var uiState = host.Services.GetRequiredService<BatchRunState>();
        var uiRenderer = host.Services.GetRequiredService<BatchSummaryRenderer>();
        var schedulerFactory = host.Services.GetRequiredService<ISchedulerFactory>();
        var triggerKey = new TriggerKey(notiSettings.Quartz.TriggerIdentity);
        var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();

        _ = Task.Run(
            () => uiRenderer.RunLiveStatusLoopAsync(
                uiState,
                () => SafeGetNextFireUtc(schedulerFactory, triggerKey),
                lifetime.ApplicationStopping),
            CancellationToken.None);
    }
    catch{

    }

    #endregion

    await host.RunAsync();

    return 0;
}
catch (Exception ex)
{
    var msg = new MessagesOptions();
    Log.Fatal(ex, "{Msg}", msg.BatchTerminated);

    // Best-effort admin alert เมื่อ batch ตาย (ไม่ block shutdown)
    try
    {
        var alertTo = msg.AlertEmailTo;
        if (!string.IsNullOrWhiteSpace(alertTo))
        {
            var host = builder.Configuration["EmailSettings:Senders:Smtp:Host"];
            var user = builder.Configuration["EmailSettings:Senders:Smtp:Username"];
            var pwdEnv = builder.Configuration["EmailSettings:Senders:Smtp:PasswordEnv"];
            var pwd = !string.IsNullOrWhiteSpace(pwdEnv)
                ? Environment.GetEnvironmentVariable(pwdEnv)
                : builder.Configuration["EmailSettings:Senders:Smtp:Password"];
            if (!string.IsNullOrWhiteSpace(host) && !string.IsNullOrWhiteSpace(user) && !string.IsNullOrWhiteSpace(pwd))
            {
                using var smtp = new MailKit.Net.Smtp.SmtpClient();
                smtp.Connect(host, 465, MailKit.Security.SecureSocketOptions.SslOnConnect);
                smtp.Authenticate(user, pwd);
                var m = new MimeKit.MimeMessage();
                m.From.Add(new MimeKit.MailboxAddress("DCR Batch-Noti", user));
                m.To.Add(MimeKit.MailboxAddress.Parse(alertTo));
                m.Subject = "[ALERT] batch-noti terminated unexpectedly";
                m.Body = new MimeKit.TextPart("plain")
                {
                    Text = $"batch-noti stopped at {DateTime.UtcNow:u} UTC.\n\nError:\n{ex}"
                };
                smtp.Send(m);
                smtp.Disconnect(true);
            }
        }
    }
    catch { /* alert failure must not mask original error */ }

    throw;
}
finally
{
    Log.CloseAndFlush();
}

static DateTimeOffset? SafeGetNextFireUtc(
    ISchedulerFactory schedulerFactory,
    TriggerKey triggerKey)
{
    try
    {
        var scheduler = schedulerFactory.GetScheduler().GetAwaiter().GetResult();
        var trigger = scheduler.GetTrigger(triggerKey).GetAwaiter().GetResult();
        return trigger?.GetNextFireTimeUtc();
    }
    catch
    {
        return null;
    }
}
