using System.Text;
using batch.Models;
using batch.Config;
using Microsoft.Extensions.Options;
using Spectre.Console;

namespace batch.Services;

public sealed class BatchSummaryRenderer
{
    private readonly NotiUiMessages _ui;
    private readonly bool _interactive;
    private readonly int _tickMs;

    public BatchSummaryRenderer(
        IOptions<MessagesOptions> messages,
        IOptions<NotiSettings> settings)
    {
        _ui = messages.Value.Ui;
        _tickMs = Math.Max(
            _ui.RenderIntervalMinMs,
            settings.Value.ProgressRenderIntervalMs);

        try
        {
            _interactive =
                settings.Value.EnableConsoleUI &&
                !Console.IsOutputRedirected;
        }
        catch
        {
            _interactive = false;
        }
    }

    public void Render(
        bool success,
        IReadOnlyDictionary<string, string> values)
    {
        try
        {
            if (!_interactive || _ui.SummaryPanelRows.Count == 0)
            {
                RenderFallbackBox(values);
                return;
            }

            var table = new Table { Border = TableBorder.None };
            table.AddColumn(
                new TableColumn(new Text(_ui.SummaryPanelMetricColumn)));
            table.AddColumn(
                new TableColumn(new Text(_ui.SummaryPanelValueColumn))
                {
                    Alignment = Justify.Right
                });

            foreach (var row in _ui.SummaryPanelRows)
            {
                var sep = row.IndexOf('|');
                if (sep <= 0)
                    continue;

                var label = row[..sep].Trim();
                var key = row[(sep + 1)..].Trim();
                var value = values.TryGetValue(key, out var v)
                    ? v
                    : "-";

                table.AddRow(new Text(label), new Text(value));
            }

            var panel = new Panel(table)
                .Header(new PanelHeader(_ui.SummaryPanelTitle))
                .Border(BoxBorder.Rounded)
                .BorderColor(success ? Color.Green : Color.Red)
                .Expand();

            AnsiConsole.WriteLine();
            AnsiConsole.Write(panel);
        }
        catch
        {

        }
    }

    public async Task RunLiveStatusLoopAsync(
        BatchRunState state,
        Func<DateTimeOffset?> getNextFireUtc,
        CancellationToken ct)
    {
        if (!_interactive || string.IsNullOrEmpty(_ui.SpinnerChars))
            return;

        var spinner = _ui.SpinnerChars.ToCharArray();
        var spinnerIndex = 0;
        var lastLineLength = 0;
        var wasRunning = false;

        try
        {
            while (!ct.IsCancellationRequested)
            {
                if (state.IsRunning)
                {
                    if (!wasRunning)
                    {
                        ClearLine(ref lastLineLength);
                        wasRunning = true;
                    }
                }
                else
                {
                    wasRunning = false;

                    var spinnerChar = spinner[spinnerIndex++ % spinner.Length];
                    var nextFire = SafeNextFire(getNextFireUtc);

                    string line;
                    if (nextFire is { } fire)
                    {
                        var remaining = fire - DateTimeOffset.UtcNow;
                        if (remaining < TimeSpan.Zero)
                            remaining = TimeSpan.Zero;

                        line = FormatTemplate(
                            _ui.LiveWaitingTemplate,
                            new Dictionary<string, string>
                            {
                                ["Spinner"] = spinnerChar.ToString(),
                                ["Countdown"] = FormatCountdown(remaining)
                            });
                    }
                    else
                    {
                        line = FormatTemplate(
                            _ui.LiveWaitingNoScheduleTemplate,
                            new Dictionary<string, string>
                            {
                                ["Spinner"] = spinnerChar.ToString()
                            });
                    }

                    DrawLine(line, ref lastLineLength);
                }

                await Task.Delay(_tickMs, ct);
            }
        }
        catch (OperationCanceledException)
        {

        }
        catch
        {

        }
        finally
        {
            ClearLine(ref lastLineLength);
        }
    }

    private static DateTimeOffset? SafeNextFire(
        Func<DateTimeOffset?> getNextFireUtc)
    {
        try
        {
            return getNextFireUtc();
        }
        catch
        {
            return null;
        }
    }

    private void RenderFallbackBox(
        IReadOnlyDictionary<string, string> values)
    {
        var box = new StringBuilder();

        foreach (var line in _ui.SummaryBoxLines)
        {
            box.AppendLine(FormatTemplate(line, values));
        }

        if (box.Length > 0)
        {
            Console.WriteLine(box.ToString());
        }
    }

    private void DrawLine(string line, ref int lastLineLength)
    {
        try
        {
            if (line.Length < lastLineLength)
            {
                line = line.PadRight(lastLineLength);
            }

            lastLineLength = line.Length;
            Console.Write($"\r{line}");
        }
        catch
        {
        }
    }

    private void ClearLine(ref int lastLineLength)
    {
        try
        {
            if (lastLineLength > 0)
            {
                Console.Write($"\r{new string(' ', lastLineLength)}\r");
                lastLineLength = 0;
            }
        }
        catch
        {
        }
    }

    private static string FormatCountdown(TimeSpan remaining)
    {
        if (remaining.TotalDays >= 1)
        {
            return $"{(int)remaining.TotalDays}d {remaining.Hours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}";
        }

        return $"{remaining.Hours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}";
    }

    private static string FormatTemplate(
        string template,
        IReadOnlyDictionary<string, string> values)
    {
        if (string.IsNullOrEmpty(template) || values is null)
            return template;

        foreach (var pair in values)
        {
            template = template.Replace(
                $"{{{pair.Key}}}",
                pair.Value);
            template = System.Text.RegularExpressions.Regex.Replace(
                template,
                $@"\{{{pair.Key}:[^}}]*\}}",
                pair.Value);
        }

        return template;
    }
}
