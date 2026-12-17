using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;

namespace freshTrace_new_.Services;

public sealed class ConfiguredUser
{
    public string Email { get; init; } = string.Empty;
    public string PasswordHash { get; init; } = string.Empty;
}

public sealed class RegisteredUser
{
    public string EmailOrPhone { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}

public sealed class ConfiguredUserStore
{
    private readonly ConfiguredUser _user;
    private readonly string _usersFilePath;
    private readonly PasswordHasher<ConfiguredUser> _configuredPasswordHasher = new();
    private readonly PasswordHasher<RegisteredUser> _registeredPasswordHasher = new();
    private static readonly object FileLock = new();
    private readonly Dictionary<string, (string Token, DateTimeOffset Expires)> _resetTokens = new(StringComparer.OrdinalIgnoreCase);

    public ConfiguredUserStore(IConfiguration configuration)
    {
        _user = new ConfiguredUser
        {
            Email = configuration["FreshTraceAuth:Email"]?.Trim() ?? string.Empty,
            PasswordHash = configuration["FreshTraceAuth:PasswordHash"] ?? string.Empty
        };

        _usersFilePath = Path.Combine(AppContext.BaseDirectory, "App_Data", "users.json");
    }

    public RegisteredUser? GetUser(string emailOrPhone)
    {
        var identifier = emailOrPhone.Trim();
        lock (FileLock)
        {
            return ReadUsers().FirstOrDefault(user =>
                string.Equals(user.EmailOrPhone, identifier, StringComparison.OrdinalIgnoreCase));
        }
    }

    public bool TryUpdateProfile(string emailOrPhone, string fullName, out string error)
    {
        var identifier = emailOrPhone.Trim();
        lock (FileLock)
        {
            var users = ReadUsers();
            var user = users.FirstOrDefault(item =>
                string.Equals(item.EmailOrPhone, identifier, StringComparison.OrdinalIgnoreCase));
            if (user is null)
            {
                error = "The account could not be found.";
                return false;
            }

            user.FullName = fullName.Trim();
            WriteUsers(users);
            error = string.Empty;
            return true;
        }
    }

    public string? CreatePasswordResetToken(string emailOrPhone)
    {
        var identifier = emailOrPhone.Trim();
        lock (FileLock)
        {
            if (ReadUsers().All(user => !string.Equals(user.EmailOrPhone, identifier, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            _resetTokens[identifier] = (token, DateTimeOffset.UtcNow.AddMinutes(15));
            return token;
        }
    }

    public bool TryResetPassword(string emailOrPhone, string token, string newPassword)
    {
        var identifier = emailOrPhone.Trim();
        lock (FileLock)
        {
            if (!_resetTokens.TryGetValue(identifier, out var reset) ||
                reset.Expires < DateTimeOffset.UtcNow ||
                !CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(reset.Token), Encoding.UTF8.GetBytes(token)))
            {
                return false;
            }

            var users = ReadUsers();
            var user = users.FirstOrDefault(item =>
                string.Equals(item.EmailOrPhone, identifier, StringComparison.OrdinalIgnoreCase));
            if (user is null)
            {
                return false;
            }

            user.PasswordHash = _registeredPasswordHasher.HashPassword(user, newPassword);
            WriteUsers(users);
            _resetTokens.Remove(identifier);
            return true;
        }
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_user.Email) &&
        !string.IsNullOrWhiteSpace(_user.PasswordHash);

    public bool ValidateCredentials(string emailOrPhone, string password)
    {
        var identifier = emailOrPhone.Trim();
        if (IsConfigured && string.Equals(identifier, _user.Email, StringComparison.OrdinalIgnoreCase))
        {
            var result = _configuredPasswordHasher.VerifyHashedPassword(_user, _user.PasswordHash, password);
            return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
        }

        lock (FileLock)
        {
            var registeredUser = ReadUsers().FirstOrDefault(user =>
                string.Equals(user.EmailOrPhone, identifier, StringComparison.OrdinalIgnoreCase));

            if (registeredUser is null)
            {
                return false;
            }

            var result = _registeredPasswordHasher.VerifyHashedPassword(registeredUser, registeredUser.PasswordHash, password);
            return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
        }
    }

    public bool TryRegister(string emailOrPhone, string fullName, string password, string role, out string error)
    {
        var identifier = emailOrPhone.Trim();
        lock (FileLock)
        {
            var users = ReadUsers();
            var alreadyExists = (IsConfigured && string.Equals(identifier, _user.Email, StringComparison.OrdinalIgnoreCase)) ||
                users.Any(user => string.Equals(user.EmailOrPhone, identifier, StringComparison.OrdinalIgnoreCase));

            if (alreadyExists)
            {
                error = "An account with those details already exists.";
                return false;
            }

            var user = new RegisteredUser
            {
                EmailOrPhone = identifier,
                FullName = fullName.Trim(),
                PasswordHash = _registeredPasswordHasher.HashPassword(new RegisteredUser(), password),
                Role = role
            };
            users.Add(user);
            WriteUsers(users);
            error = string.Empty;
            return true;
        }
    }

    public string GetDisplayName(string emailOrPhone)
    {
        if (IsConfigured && string.Equals(emailOrPhone.Trim(), _user.Email, StringComparison.OrdinalIgnoreCase))
        {
            return _user.Email;
        }

        lock (FileLock)
        {
            return ReadUsers().FirstOrDefault(user =>
                string.Equals(user.EmailOrPhone, emailOrPhone.Trim(), StringComparison.OrdinalIgnoreCase))?.FullName ?? emailOrPhone.Trim();
        }
    }

    public string? GetRole(string emailOrPhone)
    {
        lock (FileLock)
        {
            return ReadUsers().FirstOrDefault(user =>
                string.Equals(user.EmailOrPhone, emailOrPhone.Trim(), StringComparison.OrdinalIgnoreCase))?.Role;
        }
    }

    private List<RegisteredUser> ReadUsers()
    {
        if (!File.Exists(_usersFilePath))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<RegisteredUser>>(File.ReadAllText(_usersFilePath)) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private void WriteUsers(List<RegisteredUser> users)
    {
        var directory = Path.GetDirectoryName(_usersFilePath)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = $"{_usersFilePath}.{Guid.NewGuid():N}.tmp";
        var json = JsonSerializer.Serialize(users, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, _usersFilePath, true);
    }
}
