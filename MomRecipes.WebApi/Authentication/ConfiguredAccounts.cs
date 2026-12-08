using Microsoft.AspNetCore.Identity;

namespace MomRecipes.WebApi.Authentication;

internal sealed class ConfiguredAccounts
{
    private readonly Dictionary<string, Account> _accounts = new(StringComparer.OrdinalIgnoreCase);
    private readonly PasswordHasher<Account> _hasher = new();
    private readonly Account _unknown = new("", "");

    public ConfiguredAccounts(IConfiguration configuration)
    {
        _unknown.PasswordHash = _hasher.HashPassword(_unknown, Guid.NewGuid().ToString());
        AddAccount(configuration, "Admin", "admin");
        AddAccount(configuration, "User", "user");
    }

    public Account? Verify(string username, string password)
    {
        var exists = _accounts.TryGetValue(username.Trim(), out var account);
        account ??= _unknown;
        var result = _hasher.VerifyHashedPassword(account, account.PasswordHash, password);
        return exists && result != PasswordVerificationResult.Failed ? account : null;
    }

    private void AddAccount(IConfiguration configuration, string role, string defaultUsername)
    {
        var section = configuration.GetSection($"Accounts:{role}");
        var password = section["Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var username = section["Username"]?.Trim() ?? defaultUsername;
        if (username.Length is 0 or > 100 || password.Length is < 12 or > 256)
        {
            throw new InvalidOperationException($"Configure a username and a 12–256 character password for {role}.");
        }

        var account = new Account(username, role);
        account.PasswordHash = _hasher.HashPassword(account, password);
        if (!_accounts.TryAdd(username, account))
        {
            throw new InvalidOperationException("The Admin and User accounts must have different usernames.");
        }
    }

    public sealed record Account(string Username, string Role)
    {
        public string PasswordHash { get; set; } = "";
    }
}
