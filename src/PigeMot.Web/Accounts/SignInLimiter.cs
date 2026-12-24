using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Caching.Memory;

namespace PigeMot.Web.Accounts;

/// <summary>
/// Refuses password attempts for a while after several wrong ones from the same address. It does
/// not look at the username, because an attacker could then lock the player out on purpose.
/// </summary>
public sealed class SignInLimiter(TimeProvider clock) : IDisposable
{
    public const int FreeAttempts = 5;

    private static readonly TimeSpan FirstWait = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan LongestWait = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan Memory = TimeSpan.FromHours(1);

    // Limited in size, so that an attacker with many addresses cannot fill the server's memory.
    private readonly MemoryCache attempts = new(new MemoryCacheOptions { SizeLimit = 50_000 });

    /// <summary>
    /// Counts an attempt before its password is checked, so that attempts sent all at once count too.
    /// Returns how long to wait when the attempt is refused, or null when it may go on.
    /// </summary>
    public TimeSpan? Begin(IPAddress? address)
    {
        var entry = attempts.GetOrCreate(KeyOf(address), cached =>
        {
            cached.Size = 1;
            cached.SlidingExpiration = Memory;
            return new Attempts();
        })!;
        lock (entry)
        {
            var now = clock.GetUtcNow();
            if (entry.BlockedUntil > now)
            {
                return entry.BlockedUntil - now;
            }
            entry.Count++;
            if (entry.Count >= FreeAttempts)
            {
                // Each wrong password from here on doubles the wait: 1, 2, 4, 8, then 15 minutes.
                var doublings = Math.Min(entry.Count - FreeAttempts, 10);
                var wait = FirstWait * Math.Pow(2, doublings);
                entry.BlockedUntil = now + (wait < LongestWait ? wait : LongestWait);
            }
            return null;
        }
    }

    /// <summary>Forgets the attempts of an address, once its password was right.</summary>
    public void Succeeded(IPAddress? address) => attempts.Remove(KeyOf(address));

    /// <summary>Takes back an attempt whose password could not be checked.</summary>
    public void Undo(IPAddress? address)
    {
        if (attempts.TryGetValue(KeyOf(address), out Attempts? entry))
        {
            lock (entry!)
            {
                entry.Count = Math.Max(0, entry.Count - 1);
                entry.BlockedUntil = default;
            }
        }
    }

    public void Dispose() => attempts.Dispose();

    // One IPv6 customer usually has a whole /64 network, so those addresses count as one.
    private static string KeyOf(IPAddress? address)
    {
        if (address is null)
        {
            return "";
        }
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }
        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes(), 0, 8)
            : address.ToString();
    }

    private class Attempts
    {
        public int Count { get; set; }
        public DateTimeOffset BlockedUntil { get; set; }
    }
}
