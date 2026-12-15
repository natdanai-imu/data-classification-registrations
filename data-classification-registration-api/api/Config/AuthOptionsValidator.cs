using Microsoft.Extensions.Options;

namespace api.Config;
public sealed class AuthOptionsValidator : IValidateOptions<AuthOptions>
{
    private readonly IHostEnvironment _env;

    public AuthOptionsValidator(IHostEnvironment env) => _env = env;

    public ValidateOptionsResult Validate(string? name, AuthOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Jwt.SecretKey) || options.Jwt.SecretKey.Length < options.Jwt.MinSecretKeyLength)
        {
            errors.Add(string.Format(options.Messages.ValSecretKeyMissing, options.Jwt.MinSecretKeyLength));
        }

        if (options.PasswordReset.DevModeExposeToken && _env.IsProduction())
        {
            errors.Add(options.Messages.ValDevModeInProd);
        }

        if (options.Jwt.AccessTokenExpiryMinutes <= 0 || options.Jwt.RefreshTokenExpiryDays <= 0)
        {
            errors.Add(options.Messages.ValTokenExpiryInvalid);
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}
