using Microsoft.AspNetCore.Identity;

namespace freshTrace_new_.Services;

public sealed class ConfiguredUser
{
    public string Email { get; init; } = string.Empty;
    public string PasswordHash { get; init; } = string.Empty;
}

public sealed class ConfiguredUserStore
{
    private readonly ConfiguredUser _user;
    private readonly PasswordHasher<ConfiguredUser> _passwordHasher = new();

    public ConfiguredUserStore(IConfiguration configuration)
    {
        _user = new ConfiguredUser
        {
            Email = configuration["FreshTraceAuth:Email"]?.Trim() ?? string.Empty,
            PasswordHash = configuration["FreshTraceAuth:PasswordHash"] ?? string.Empty
        };
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_user.Email) &&
        !string.IsNullOrWhiteSpace(_user.PasswordHash);

    public bool ValidateCredentials(string emailOrPhone, string password)
    {
        if (!IsConfigured || !string.Equals(emailOrPhone.Trim(), _user.Email, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var result = _passwordHasher.VerifyHashedPassword(_user, _user.PasswordHash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }

    public string GetDisplayName() => _user.Email;
}
