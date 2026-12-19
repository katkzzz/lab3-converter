using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;

sealed class UserService : IUserService
{
    private readonly AccountDatabase _database;

    public UserService(AccountDatabase database)
    {
        _database = database;
    }
    static string Hash(string password, string salt) => Convert.ToHexString(Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromHexString(salt), 100000, HashAlgorithmName.SHA256, 32));
    private void Save() => _database.SaveChanges();
    void Create(string name, string password, string role)
    {
        var salt = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        _database.Accounts.Add(new StoredAccount { Name = name, Hash = Hash(password, salt), Salt = salt, Role = role });
        Save();
    }
    public Account? Check(string name, string password)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrEmpty(password))
            return null;

        {
            var account = _database.Accounts.FirstOrDefault(account => account.Name == name);
            return account != null && CryptographicOperations.FixedTimeEquals(Convert.FromHexString(account.Hash), Convert.FromHexString(Hash(password, account.Salt))) ? account.ToAccount() : null;
        }
    }
    public object List()
    {

        return _database.Accounts.Select(account => new { account.Name, account.Role, account.Modules }).ToArray();
    }
    public bool Allowed(string name, string module)
    {

        return _database.Accounts.Any(account => account.Name == name && account.Modules.Contains(module));
    }
    public void Add(NewUser user)
    {

        {
            if (string.IsNullOrWhiteSpace(user.Name) || string.IsNullOrEmpty(user.Password) || user.Password.Length < 8 || _database.Accounts.Any(account => account.Name == user.Name))
                throw new ArgumentException("Уникальный логин и пароль от 8 символов обязательны");
            Create(user.Name, user.Password, "User");
        }
    }
    public void Set(Rights rights)
    {

        {
            var account = _database.Accounts.SingleOrDefault(account => account.Name == rights.Name)
                ?? throw new ArgumentException("Пользователь не найден");
            account.Modules = rights.Modules.Distinct().ToArray();
            Save();
        }
    }
}





