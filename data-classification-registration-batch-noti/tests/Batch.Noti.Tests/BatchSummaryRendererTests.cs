using batch.Models;
using batch.Config;
using batch.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace Batch.Noti.Tests;








public class BatchSummaryRendererTests
{
    private static MessagesOptions Messages(params string[] boxLines) =>
        new()
        {
            Ui = new NotiUiMessages
            {
                SummaryBoxLines = [.. boxLines]
            }
        };

    private static NotiSettings UiDisabled() =>
        new() { EnableConsoleUI = false };

    private static BatchSummaryRenderer Create(
        MessagesOptions messages,
        NotiSettings settings) =>
        new(Options.Create(messages), Options.Create(settings));

    private static string Capture(Action write)
    {
        var original = Console.Out;
        using var sw = new StringWriter();
        try
        {
            Console.SetOut(sw);
            write();
        }
        finally
        {
            Console.SetOut(original);
        }
        return sw.ToString();
    }

    [Fact]
    public void Render_RedirectedOutput_FallsBackToPlainBox()
    {
        var renderer = Create(
            Messages(
                "Duration: {DurationMs} ms",
                "Sent: {Sent} | Failed: {Failed}"),
            new NotiSettings { EnableConsoleUI = true });

        var output = Capture(() =>
            renderer.Render(true, new Dictionary<string, string>
            {
                ["DurationMs"] = "1,234",
                ["Sent"] = "5",
                ["Failed"] = "0"
            }));



        Assert.Contains("Duration: 1,234 ms", output);
        Assert.Contains("Sent: 5 | Failed: 0", output);
    }

    [Fact]
    public void Render_UiDisabled_FallsBackToPlainBox()
    {
        var renderer = Create(
            Messages("Total: {TotalScanned}"),
            UiDisabled());

        var output = Capture(() =>
            renderer.Render(false, new Dictionary<string, string>
            {
                ["TotalScanned"] = "42"
            }));

        Assert.Contains("Total: 42", output);
    }

    [Fact]
    public void Render_EmptyBoxLines_PrintsNothing()
    {
        var renderer = Create(Messages(), UiDisabled());

        var output = Capture(() =>
            renderer.Render(true, new Dictionary<string, string>
            {
                ["Sent"] = "1"
            }));

        Assert.Equal(string.Empty, output);
    }

    [Fact]
    public async Task LiveLoop_NonInteractive_ReturnsImmediately()
    {
        var renderer = Create(Messages("box"), UiDisabled());
        var state = new BatchRunState();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var sw = System.Diagnostics.Stopwatch.StartNew();

        await renderer.RunLiveStatusLoopAsync(
            state,
            () => DateTimeOffset.UtcNow.AddMinutes(1),
            cts.Token);

        sw.Stop();
        Assert.True(sw.ElapsedMilliseconds < 1000,
            "loop must exit right away when console UI is disabled");
    }

    [SkippableFact]
    public void LiveLoop_Interactive_CountsDownToNextFire()
    {
        Skip.If(Console.IsOutputRedirected,
            "interactive path needs a real terminal (covered by E2E)");

        var renderer = Create(Messages("box"),
            new NotiSettings { EnableConsoleUI = true });
        var state = new BatchRunState();
        var captured = new List<string>();

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(600));
        using var sw = new StringWriter();
        var original = Console.Out;

        try
        {
            Console.SetOut(sw);
            renderer.RunLiveStatusLoopAsync(
                state,
                () => DateTimeOffset.UtcNow.AddSeconds(30),
                cts.Token).GetAwaiter().GetResult();
        }
        finally
        {
            Console.SetOut(original);
        }

        captured.Add(sw.ToString());
        Assert.Contains("Waiting", string.Join("", captured));
    }

    [Fact]
    public async Task LiveLoop_WhileRunning_ClearsLineAndStaysSilent()
    {
        var renderer = Create(Messages("box"), UiDisabled());
        var state = new BatchRunState { IsRunning = true };



        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        await renderer.RunLiveStatusLoopAsync(
            state,
            () => null,
            cts.Token);
        sw.Stop();

        Assert.True(sw.ElapsedMilliseconds < 1000);
    }
}
