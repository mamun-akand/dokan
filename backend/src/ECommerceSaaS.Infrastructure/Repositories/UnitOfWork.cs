using ECommerceSaaS.Application.Interfaces.Repositories;
using ECommerceSaaS.Infrastructure.Generated;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ECommerceSaaS.Infrastructure.Repositories;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;

    public UnitOfWork(AppDbContext db) => _db = db;

    public async Task<IUnitOfWorkScope> BeginAsync(CancellationToken ct)
    {
        if (_db.Database.CurrentTransaction is not null)
        {
            return new NestedScope();
        }

        return new Scope(await _db.Database.BeginTransactionAsync(ct));
    }

    private sealed class Scope : IUnitOfWorkScope
    {
        private readonly IDbContextTransaction _transaction;
        private bool _committed;

        public Scope(IDbContextTransaction transaction) => _transaction = transaction;

        public async Task CommitAsync(CancellationToken ct)
        {
            await _transaction.CommitAsync(ct);
            _committed = true;
        }

        public async ValueTask DisposeAsync()
        {
            if (!_committed)
            {
                await _transaction.RollbackAsync();
            }

            await _transaction.DisposeAsync();
        }
    }

    private sealed class NestedScope : IUnitOfWorkScope
    {
        public Task CommitAsync(CancellationToken ct) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

public sealed class NumberSeriesRepository : INumberSeriesRepository
{
    private readonly AppDbContext _db;

    public NumberSeriesRepository(AppDbContext db) => _db = db;

    public async Task<string> NextAsync(int accountId, int branchId, string seriesCode, CancellationToken ct)
    {
        var allocated = await TakeAsync(accountId, branchId, seriesCode, ct);

        if (allocated is null)
        {
            try
            {
                _db.NumberSeries.Add(new NumberSeries
                {
                    AccountId = accountId,
                    BranchId = branchId,
                    SeriesCode = seriesCode,
                    Prefix = DefaultPrefix(seriesCode),
                    NextNumber = 1,
                    PaddingLength = 6,
                    IsActive = true,
                    CreatedBy = 0,
                });

                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                _db.ChangeTracker.Clear();
            }

            allocated = await TakeAsync(accountId, branchId, seriesCode, ct) ?? throw new InvalidOperationException($"Could not allocate a {seriesCode} number");
        }

        var (number, prefix, padding, suffix) = allocated.Value;

        return $"{prefix}{number.ToString().PadLeft(padding, '0')}{suffix}";
    }

    private async Task<(long Number, string Prefix, int Padding, string Suffix)?> TakeAsync(int accountId, int branchId, string seriesCode, CancellationToken ct)
    {
        var connection = _db.Database.GetDbConnection();

        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync(ct);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = _db.Database.CurrentTransaction?.GetDbTransaction();
        command.CommandText = """
            UPDATE dbo.NumberSeries WITH (UPDLOCK, ROWLOCK)
            SET    NextNumber = NextNumber + 1, UpdatedAt = SYSUTCDATETIME()
            OUTPUT deleted.NextNumber, ISNULL(deleted.Prefix, N''), deleted.PaddingLength, ISNULL(deleted.Suffix, N'')
            WHERE  AccountId = @AccountId AND BranchId = @BranchId AND SeriesCode = @SeriesCode AND IsDeleted = 0;
            """;
        command.Parameters.Add(new SqlParameter("@AccountId", accountId));
        command.Parameters.Add(new SqlParameter("@BranchId", branchId));
        command.Parameters.Add(new SqlParameter("@SeriesCode", seriesCode));

        await using var reader = await command.ExecuteReaderAsync(ct);

        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        return (reader.GetInt64(0), reader.GetString(1), reader.GetByte(2), reader.GetString(3));
    }

    private static string DefaultPrefix(string seriesCode) => seriesCode switch
    {
        "ORDER" => "ORD-",
        "PURCHASE" => "PUR-",
        "INVENTORY" => "INV-",
        "CUSTOMER" => "C-",
        "ITEM" => "ITM-",
        _ => seriesCode + "-",
    };
}
