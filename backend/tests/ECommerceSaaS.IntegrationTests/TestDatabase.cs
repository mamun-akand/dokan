using System.Diagnostics;
using Microsoft.Data.SqlClient;

namespace ECommerceSaaS.IntegrationTests;

internal static class TestDatabase
{
    public const string Name = "ECommerceSaaS_Test";

    public const string ConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=" + Name + ";Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    private const string KnownPasswordHash =
        "AQAAAAEAAYagAAAAEC9aw2P/UIfrl2WAS7is9is9Uw/+ZpM2UNj5U8Fhp34q9SThrWnQjjujd9YnTsoERg==";

    public const string Password = "Admin@123";

    public const string FirstAccountCode = "NGS";
    public const string FirstAccountOwner = "owner@noakhalistore.com";

    public const string SecondAccountCode = "FENIBAZAR";
    public const string SecondAccountOwner = "owner@fenibazar.com";

    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static bool _ready;

    public static async Task EnsureReadyAsync()
    {
        await Gate.WaitAsync();

        try
        {
            if (_ready)
            {
                return;
            }

            RunDatabaseScripts();
            await SeedSecondAccountAsync();

            _ready = true;
        }
        finally
        {
            Gate.Release();
        }
    }

    private static void RunDatabaseScripts()
    {
        var script = FindRepositoryFile(Path.Combine("database", "Scripts", "RunAll.ps1"));

        var process = Process.Start(new ProcessStartInfo
        {
            FileName = "powershell.exe",
            ArgumentList =
            {
                "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script,
                "-Database", Name, "-IncludeDemoData",
            },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        }) ?? throw new InvalidOperationException("Could not start powershell.exe to build the test database.");

        var output = process.StandardOutput.ReadToEnd();
        var errors = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"RunAll.ps1 failed ({process.ExitCode}).{Environment.NewLine}{output}{errors}");
        }
    }

    private static async Task SeedSecondAccountAsync()
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string sql = """
            DECLARE @AccountCode NVARCHAR(50)  = @Code;
            DECLARE @OwnerEmail  NVARCHAR(256) = @Email;
            DECLARE @OwnerHash   NVARCHAR(500) = @Hash;

            IF NOT EXISTS (SELECT 1 FROM dbo.Account WHERE AccountCode = @AccountCode)
                INSERT INTO dbo.Account (AccountCode, Name, Email, CountryCode, CurrencyCode, TimeZoneId, CreatedBy)
                VALUES (@AccountCode, N'Feni Bazar Store', N'hello@fenibazar.com', 'BD', 'BDT', N'Asia/Dhaka', 0);

            DECLARE @AccountId INT = (SELECT AccountId FROM dbo.Account WHERE AccountCode = @AccountCode);

            IF NOT EXISTS (SELECT 1 FROM dbo.Branch WHERE AccountId = @AccountId AND BranchCode = N'MAIN')
                INSERT INTO dbo.Branch (AccountId, BranchCode, Name, City, CountryCode, IsDefault, CreatedBy)
                VALUES (@AccountId, N'MAIN', N'Feni', N'Feni', 'BD', 1, 0);

            DECLARE @BranchId INT = (SELECT BranchId FROM dbo.Branch WHERE AccountId = @AccountId AND BranchCode = N'MAIN');

            IF NOT EXISTS (SELECT 1 FROM dbo.Warehouse WHERE AccountId = @AccountId AND WarehouseCode = N'MAIN-WH')
                INSERT INTO dbo.Warehouse (AccountId, BranchId, WarehouseCode, Name, City, CountryCode, IsDefault, CreatedBy)
                VALUES (@AccountId, @BranchId, N'MAIN-WH', N'Feni Store Room', N'Feni', 'BD', 1, 0);

            INSERT INTO dbo.Role (AccountId, BranchId, RoleCode, Name, Description, IsSystemRole, CreatedBy)
            SELECT @AccountId, 0, t.RoleCode, t.Name, t.Description, 1, 0
            FROM   dbo.Role t
            WHERE  t.AccountId = 0 AND t.IsDeleted = 0
              AND  NOT EXISTS (SELECT 1 FROM dbo.Role x WHERE x.AccountId = @AccountId AND x.RoleCode = t.RoleCode);

            INSERT INTO dbo.RolePermission (AccountId, BranchId, RoleId, PermissionId, CreatedBy)
            SELECT @AccountId, 0, mine.RoleId, tg.PermissionId, 0
            FROM   dbo.Role tmpl
            JOIN   dbo.RolePermission tg ON tg.RoleId = tmpl.RoleId AND tg.AccountId = 0 AND tg.IsDeleted = 0
            JOIN   dbo.Role mine        ON mine.AccountId = @AccountId AND mine.RoleCode = tmpl.RoleCode AND mine.IsDeleted = 0
            WHERE  tmpl.AccountId = 0 AND tmpl.IsDeleted = 0
              AND  NOT EXISTS (SELECT 1 FROM dbo.RolePermission x
                               WHERE x.AccountId = @AccountId AND x.RoleId = mine.RoleId AND x.PermissionId = tg.PermissionId);

            IF NOT EXISTS (SELECT 1 FROM dbo.[User] WHERE AccountId = @AccountId AND Email = @OwnerEmail)
                INSERT INTO dbo.[User] (AccountId, BranchId, UserName, Email, FullName, PasswordHash, UserType, IsEmailConfirmed, CreatedBy)
                VALUES (@AccountId, @BranchId, N'fenibazar', @OwnerEmail, N'Rafiqul Alam', @OwnerHash, 1, 1, 0);

            DECLARE @OwnerId INT = (SELECT UserId FROM dbo.[User] WHERE AccountId = @AccountId AND Email = @OwnerEmail);

            IF NOT EXISTS (SELECT 1 FROM dbo.UserBranch WHERE AccountId = @AccountId AND UserId = @OwnerId AND BranchId = 0)
                INSERT INTO dbo.UserBranch (UserId, AccountId, BranchId, IsDefault, CreatedBy)
                VALUES (@OwnerId, @AccountId, 0, 0, 0);

            DECLARE @OwnerRoleId INT =
                (SELECT RoleId FROM dbo.Role WHERE AccountId = @AccountId AND RoleCode = N'AccountOwner' AND IsDeleted = 0);

            IF NOT EXISTS (SELECT 1 FROM dbo.UserRole WHERE AccountId = @AccountId AND UserId = @OwnerId AND RoleId = @OwnerRoleId)
                INSERT INTO dbo.UserRole (AccountId, BranchId, UserId, RoleId, CreatedBy)
                VALUES (@AccountId, 0, @OwnerId, @OwnerRoleId, 0);
            """;

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@Code", SecondAccountCode);
        command.Parameters.AddWithValue("@Email", SecondAccountOwner);
        command.Parameters.AddWithValue("@Hash", KnownPasswordHash);

        await command.ExecuteNonQueryAsync();
    }

    private static string FindRepositoryFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find {relativePath} above {AppContext.BaseDirectory}.");
    }
}
