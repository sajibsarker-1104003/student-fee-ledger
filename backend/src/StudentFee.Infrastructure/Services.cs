using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using StudentFee.Application.Abstractions;
using StudentFee.Domain;

namespace StudentFee.Infrastructure;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

/// <summary>
/// Per-branch gap-free receipt numbers. The counter row is incremented INSIDE the payment transaction,
/// so a failed/rolled-back payment also rolls back its number (no gaps), and the row lock makes it safe
/// across many app instances.
/// </summary>
public sealed class ReceiptNumberService : IReceiptNumberService
{
    private readonly AppDbContext _db;
    public ReceiptNumberService(AppDbContext db) => _db = db;

    public async Task<string> NextAsync(Guid branchId, CancellationToken ct)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"INSERT INTO branch_receipt_counters (branch_id, last_number)
               VALUES ({branchId}, 1)
               ON CONFLICT (branch_id)
               DO UPDATE SET last_number = branch_receipt_counters.last_number + 1", ct);

        var seq = await _db.Database
            .SqlQuery<long>($"SELECT last_number AS \"Value\" FROM branch_receipt_counters WHERE branch_id = {branchId}")
            .SingleAsync(ct);

        return ReceiptNumber.Format(seq);
    }
}

public sealed class StudentRowLocker : IStudentRowLocker
{
    private readonly AppDbContext _db;
    public StudentRowLocker(AppDbContext db) => _db = db;

    public async Task LockStudentRowAsync(Guid studentId, CancellationToken ct)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM students WHERE id = {studentId} FOR UPDATE", ct);
    }
}

/// <summary>
/// Redis lock (SET NX PX + token-checked release via Lua). Fail-safe: if Redis is down the call throws
/// and the payment is rejected instead of risking a double-spend.
/// </summary>
public sealed class RedisDistributedLock : IDistributedLock
{
    private const string ReleaseScript =
        "if redis.call('get', KEYS[1]) == ARGV[1] then return redis.call('del', KEYS[1]) else return 0 end";

    private readonly IConnectionMultiplexer _redis;
    public RedisDistributedLock(IConnectionMultiplexer redis) => _redis = redis;

    public async Task<IAsyncDisposable> AcquireAsync(string key, TimeSpan ttl, TimeSpan wait, CancellationToken ct)
    {
        var db = _redis.GetDatabase();
        var token = Guid.NewGuid().ToString("N");
        var deadline = DateTime.UtcNow + wait;

        while (true)
        {
            ct.ThrowIfCancellationRequested();
            if (await db.StringSetAsync(key, token, ttl, When.NotExists))
                return new Handle(db, key, token);

            if (DateTime.UtcNow >= deadline)
                throw new LockUnavailableException(
                    "Another payment for this student is being processed. Please wait a moment and try again.");

            await Task.Delay(Random.Shared.Next(15, 45), ct);
        }
    }

    private sealed class Handle : IAsyncDisposable
    {
        private readonly IDatabase _db;
        private readonly string _key;
        private readonly string _token;

        public Handle(IDatabase db, string key, string token) { _db = db; _key = key; _token = token; }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await _db.ScriptEvaluateAsync(ReleaseScript, new RedisKey[] { _key }, new RedisValue[] { _token });
            }
            catch
            {
                // lock expires by itself (TTL); never mask the real result of the request
            }
        }
    }
}
