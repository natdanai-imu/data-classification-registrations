using batch.Config;

namespace batch.Services;

public class SenderAccountResolver
{
    private readonly EmailSettings _settings;

    public SenderAccountResolver(EmailSettings settings)
    {
        _settings = settings;
    }

    public SmtpProfile? Resolve(string? department)
    {
        if (string.IsNullOrWhiteSpace(department))
            return null;

        var key = _settings.DepartmentSenders.Keys
            .FirstOrDefault(k => string.Equals(k, department, StringComparison.OrdinalIgnoreCase));

        if (key == null)
            return null;

        if (!_settings.DepartmentSenders.TryGetValue(key, out var senderKey))
            return null;

        return _settings.Senders.TryGetValue(senderKey, out var profile) ? profile : null;
    }
}
