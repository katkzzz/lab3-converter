using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

static class DatabaseInitializer
{
    public static void Initialize(AccountDatabase database, AppPaths paths, IConfiguration configuration)
    {
        database.Database.Migrate();
        if (database.Accounts.Any())
            return;

        // Import only into an empty database. Preserve existing hashes and the source file.
        if (File.Exists(paths.UsersFile))
        {
            var accounts = JsonSerializer.Deserialize<List<Account>>(File.ReadAllText(paths.UsersFile))
                ?? throw new InvalidDataException("Не удалось прочитать прежних пользователей.");
            database.Accounts.AddRange(accounts.Select(StoredAccount.From));
            database.SaveChanges();
            if (accounts.Count > 0)
                return;
        }

        var password = configuration["Bootstrap:AdminPassword"];
        if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
            throw new InvalidOperationException("Для пустой БД задайте Bootstrap:AdminPassword через User Secrets (от 12 символов). См. README.md.");
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100000, HashAlgorithmName.SHA256, 32);
        database.Accounts.Add(new StoredAccount
        {
            Name = "admin",
            Role = "Admin",
            Salt = Convert.ToHexString(salt),
            Hash = Convert.ToHexString(hash)
        });
        database.SaveChanges();
    }
}
