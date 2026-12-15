using batch.HealthChecks;
using batch.Interfaces;
using batch.Jobs;
using batch.Config;
using batch.Models;
using batch.Repositories;
using batch.Services;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using Quartz;

using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;


Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateBootstrapLogger();

var terminatedMessage = "batch-expire terminated unexpectedly";
var builder = WebApplication.CreateBuilder(args);

try
{



    builder.Configuration.AddJsonFile(
        "appsettings.secrets.json",
        optional: true,
        reloadOnChange: true);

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
    var configs = cfgDb.GetCollection<BsonDocument>("batchexpireconfig");

    var runtimeConfigProvider =
        new BatchConfigurationProvider(configs, "BatchSettings");

    // .NET 10: ConfigurationManager ไม่มี public Add / extension
    // ConfigurationBuilderExtensions.Add ถูกลบแล้ว → cast ไป IConfigurationBuilder
    ((IConfigurationBuilder)builder.Configuration).Add(
        new BatchConfigurationSource
        {
            Configs = configs,
            Section = "BatchSettings",
            Provider = runtimeConfigProvider
        });

    // instance เดียวกันกับ config root → polling host reload ได้
    builder.Services.AddSingleton(runtimeConfigProvider);
    builder.Services.AddHostedService<ConfigReloadHostedService>();

    // Fail-fast: ลองอ่าน config จริง (retry 3 ครั้ง ห่างกัน 2s) ก่อนขึ้น worker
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
            new ErrorMessagesOptions().ConfigUnavailableFatal
                .Replace("{Status}", runtimeConfigProvider.LastResult.ToString())
                .Replace("{Message}", runtimeConfigProvider.StatusMessage ?? ""));
        return 1;
    }


    builder.Host.UseSerilog((ctx, lc) =>
{

    lc.ReadFrom.Configuration(ctx.Configuration);


    var mongo =
        ctx.Configuration
            .GetSection("MongoDbSettings")
            .Get<MongoDbSettings>();

    if (mongo is not null)
    {
        var clientSettings =
            MongoClientSettings.FromConnectionString(
                mongo.ConnectionString);

        clientSettings.UseTls = mongo.UseTls;

        var db =
            new MongoClient(clientSettings)
                .GetDatabase(mongo.DatabaseName);

        lc.WriteTo.MongoDBBson(cfg =>
        {
            cfg.SetMongoDatabase(db);
            cfg.SetCollectionName(mongo.Logging.CollectionName);


            if (mongo.Logging.TtlDays > 0)
            {
                cfg.SetExpireTTL(
                    TimeSpan.FromDays(mongo.Logging.TtlDays));
            }
        });
    }
});

    #region OPTIONS

    builder.Services
        .AddOptions<MongoDbSettings>()
        .Bind(builder.Configuration.GetSection("MongoDbSettings"))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    builder.Services
        .AddOptions<BatchSettings>()
        .Bind(builder.Configuration.GetSection("BatchSettings"))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    #endregion

    #region MONGO CLIENT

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




        clientSettings.Compressors =
            new List<MongoDB.Driver.Core.Configuration.CompressorConfiguration>
            {
                new(
                    MongoDB.Driver.Core.Compression.CompressorType.Zlib),
                new(
                    MongoDB.Driver.Core.Compression.CompressorType.Snappy)
            };

        return new MongoClient(clientSettings);
    });

    #endregion

    #region DEPENDENCY INJECTION

    builder.Services.AddScoped<
        IDataRegistrationRepository,
        DataRegistrationRepository>();

    builder.Services.AddScoped<
        IDataDestructionRepository,
        DataDestructionRepository>();


    builder.Services.AddSingleton<ExpireCalculator>();



    builder.Services.AddScoped<
        IBatchExpireService,
        BatchExpireService>();

    #endregion

    #region HEALTH CHECKS

    var mongoOpts =
        builder.Configuration
            .GetSection("MongoDbSettings")
            .Get<MongoDbSettings>()!;

    builder.Services
        .AddHealthChecks()
        .AddCheck<MongoHealthCheck>(
            mongoOpts.HealthCheck.Name,
            tags: [mongoOpts.HealthCheck.Tag]);

    var appSettings =
        builder.Configuration
            .GetSection("BatchSettings:App")
            .Get<AppSettings>()!;

    var healthCheckPort =
        builder.Configuration.GetValue<int?>(
            "HealthCheck:Port")
        ?? throw new InvalidOperationException(
            appSettings.HealthCheckPortRequired);

    builder.WebHost.UseUrls(
        $"{appSettings.ListenerHost}:{healthCheckPort}");

    #endregion

    #region QUARTZ

    var batchSettings =
        builder.Configuration
            .GetSection("BatchSettings")
            .Get<BatchSettings>()!;

    // ===== DEBUG RUNTIME CONFIG =====
    Log.Information(
        "DEBUG CronExpression = '{Cron}'",
        batchSettings.CronExpression);

    Log.Information(
        "DEBUG Config CronExpression = '{Cron}'",
        builder.Configuration["BatchSettings:CronExpression"]);

    Log.Information(
        "DEBUG Provider LastVersion = {Version}",
        runtimeConfigProvider.LastVersion);

    Log.Information(
        "DEBUG Provider LastResult = {Result}",
        runtimeConfigProvider.LastResult);

    Log.Information(
        "DEBUG Provider Status = {Status}",
        runtimeConfigProvider.StatusMessage);
    // ===== END DEBUG =====

    terminatedMessage =
        batchSettings.ErrorMessages.BatchExpireTerminated;

    Log.Information(
        batchSettings.Messages.ConfigReloaded,
        runtimeConfigProvider.LastVersion);


    // ===== QUARTZ REGISTRATION =====

    builder.Services.AddQuartz(q =>
    {
        var jobKey = new JobKey(nameof(BatchExpireJob));

        q.AddJob<BatchExpireJob>(opts =>
            opts.WithIdentity(jobKey));

        var cron =
            batchSettings.CronExpression
            ?? throw new InvalidOperationException(
                batchSettings.App.CronExpressionRequired);

        q.AddTrigger(trigger => trigger
            .ForJob(jobKey)
            .WithIdentity(
                batchSettings.Quartz.TriggerIdentity)
            .WithCronSchedule(
                cron,
                x => x.WithMisfireHandlingInstructionDoNothing()));
    });

    builder.Services.AddQuartzHostedService(options =>
    {
        options.WaitForJobsToComplete =
            batchSettings.Quartz.WaitForJobsToComplete;
    });

    builder.Services.AddHostedService<CronReschedulerHostedService>();
    
    #endregion

    var app = builder.Build();

    #region HEALTH CHECK ENDPOINT

    _ = mongoOpts;
    var healthEndpoint = appSettings.HealthEndpoint;
    var serviceName = appSettings.ServiceName;
    var versionFallback = appSettings.VersionFallback;
    var contentType = appSettings.ContentType;

    app.MapHealthChecks(healthEndpoint, new HealthCheckOptions
    {
        ResponseWriter = async (ctx, report) =>
        {
            ctx.Response.ContentType = contentType;
            var json = System.Text.Json.JsonSerializer.Serialize(new
            {
                service = serviceName,
                version = typeof(Program).Assembly.GetName().Version?.ToString() ?? versionFallback,
                status = report.Status.ToString(),
                timestamp = DateTime.UtcNow,
                checks = report.Entries.Select(e => new
                {
                    name = e.Key,
                    status = e.Value.Status.ToString(),
                    description = e.Value.Description,
                    duration = e.Value.Duration.TotalMilliseconds
                })
            });
            await ctx.Response.WriteAsync(json);
        }
    });

    #endregion

    await app.RunAsync();

    return 0;
}
catch (Exception ex)
{
    Log.Fatal(ex, "{Msg}", terminatedMessage);

    throw;
}
finally
{
    Log.CloseAndFlush();
}
