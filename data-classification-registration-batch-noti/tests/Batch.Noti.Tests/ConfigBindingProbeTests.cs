using batch.Config;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Driver;
using Xunit;

namespace Batch.Noti.Tests;

public class ConfigBindingProbeTests
{





    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null &&
               !File.Exists(Path.Combine(dir.FullName, "appsettings.json")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir.FullName;
    }

    [Fact]
    public void Senders_Dictionary_BindsEnvOverridesOverSecrets()
    {
        var path = RepoRoot();

        var config = new ConfigurationBuilder()
            .SetBasePath(path)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.secrets.json", optional: true)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["EmailSettings:Senders:Smtp:Host"] = "127.0.0.1",
                ["EmailSettings:Senders:Smtp:Port"] = "2525",
                ["EmailSettings:Senders:Smtp:Username"] = "e2e@test.local",
                ["EmailSettings:Senders:Smtp:Password"] = "e2epass",
                ["EmailSettings:Senders:Smtp:UseSsl"] = "false",
                ["EmailSettings:Senders:Smtp2:Host"] = "127.0.0.1",
                ["EmailSettings:Senders:Smtp2:Port"] = "2525",
                ["EmailSettings:Senders:Smtp2:Username"] = "e2e2@test.local",
                ["EmailSettings:Senders:Smtp2:Password"] = "e2epass2",
                ["EmailSettings:Senders:Smtp2:UseSsl"] = "false"
            })
            .Build();

        var settings = new EmailSettings();
        config.GetSection("EmailSettings").Bind(settings);

        Assert.NotNull(settings.Senders);
        Assert.True(settings.Senders.ContainsKey("Smtp"), "Smtp missing: " + string.Join(",", settings.Senders.Keys));
        Assert.True(settings.Senders.ContainsKey("Smtp2"), "Smtp2 missing");
        Assert.Equal("127.0.0.1", settings.Senders["Smtp2"].Host);
        Assert.Equal("e2e2@test.local", settings.Senders["Smtp2"].Username);
        Assert.Equal("e2epass2", settings.Senders["Smtp2"].Password);
        Assert.Equal(2525, settings.Senders["Smtp2"].Port);
        Assert.False(settings.Senders["Smtp2"].UseSsl);
        Assert.Equal("dmobile.7345@gmail.com", settings.Senders["Smtp2"].FromEmail);
    }

    [SkippableFact]
    public void Ui_Section_BindsAllTerminalUiKeys()
    {
        var path = RepoRoot();

        var fileConfig = new ConfigurationBuilder()
            .SetBasePath(path)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();
        var mongoSettings = fileConfig.GetSection("MongoDbSettings")
            .Get<MongoDbSettings>()!;

        var client = new MongoClient(mongoSettings.ConnectionString);




        try
        {
            client.GetDatabase(mongoSettings.DatabaseName)
                .RunCommand<BsonDocument>(new BsonDocument("ping", 1));
        }
        catch
        {
            Skip.If(true, "MongoDB not reachable — test skipped (no local MongoDB)");
            return;
        }
        var db = client.GetDatabase(mongoSettings.DatabaseName);

        var config = new ConfigurationBuilder()
            .Add(new NotiConfigurationSource
            {
                Configs = db.GetCollection<BsonDocument>("batchnoticonfig"),
                Section = "NotiSettings"
            })
            .Build();

        var messages = new MessagesOptions();
        config.GetSection("Messages").Bind(messages);

        var ui = messages.Ui;
        Assert.NotNull(ui);


        Assert.False(string.IsNullOrEmpty(ui.SpinnerChars));
        Assert.False(string.IsNullOrEmpty(ui.ProgressTitle));
        Assert.False(string.IsNullOrEmpty(ui.ProgressLineTemplate));
        Assert.False(string.IsNullOrEmpty(ui.ProgressFallbackTemplate));
        Assert.False(string.IsNullOrEmpty(ui.BarFilledChar));
        Assert.False(string.IsNullOrEmpty(ui.BarEmptyChar));
        Assert.False(string.IsNullOrEmpty(ui.SummaryPanelTitle));
        Assert.Equal("Metric", ui.SummaryPanelMetricColumn);
        Assert.Equal("Value", ui.SummaryPanelValueColumn);
        Assert.False(string.IsNullOrEmpty(ui.LiveWaitingTemplate));
        Assert.False(string.IsNullOrEmpty(ui.LiveWaitingNoScheduleTemplate));


        Assert.True(ui.SummaryBoxLines.Count > 0, "SummaryBoxLines must be populated from appsettings");
        Assert.True(ui.SummaryPanelRows.Count > 0, "SummaryPanelRows must be populated from appsettings");
        Assert.Contains(ui.SummaryPanelRows, r => r.Contains("DurationMs"));
    }

    [Fact]
    public void Messages_EmailConnectFailed_IsConfigDriven()
    {
        var path = RepoRoot();

        var config = new ConfigurationBuilder()
            .SetBasePath(path)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.secrets.json", optional: true)
            .Build();

        var messages = new MessagesOptions();
        config.GetSection("Messages").Bind(messages);

        Assert.False(string.IsNullOrEmpty(messages.EmailConnectFailed));
        Assert.Contains("{Account}", messages.EmailConnectFailed);
    }
}
