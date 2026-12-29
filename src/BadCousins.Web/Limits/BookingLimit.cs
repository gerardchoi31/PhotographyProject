using System.Net;
using System.Net.Sockets;

namespace BadCousins.Web.Limits;

/// <summary>
/// Limits saved bookings by network address, so nobody can fill a calendar or send many emails through the form.
/// A place is taken before saving and given back when nothing is saved: requests at the same moment cannot pass the
/// limit together, and refused bookings do not count.
/// </summary>
public sealed class BookingLimit(TimeProvider timeProvider)
{
    public const int Bookings = 5;

    public static readonly TimeSpan Window = TimeSpan.FromHours(24);

    private readonly Lock _lock = new();
    private readonly Dictionary<IPAddress, List<DateTimeOffset>> _taken = [];

    /// <summary>Returns false, taking nothing, when the address has no place left.</summary>
    public bool TryTake(IPAddress? address)
    {
        var network = GetNetwork(address);
        var now = timeProvider.GetUtcNow();

        lock (_lock)
        {
            RemoveExpired(now);

            if (!_taken.TryGetValue(network, out var times))
            {
                _taken[network] = times = [];
            }

            if (times.Count >= Bookings)
            {
                return false;
            }

            times.Add(now);
            return true;
        }
    }

    /// <summary>Undoes one successful <see cref="TryTake"/>.</summary>
    public void GiveBack(IPAddress? address)
    {
        lock (_lock)
        {
            if (_taken.TryGetValue(GetNetwork(address), out var times) && times.Count > 0)
            {
                times.RemoveAt(times.Count - 1);
            }
        }
    }

    // Every address is checked, so the ones that never return do not stay in memory.
    private void RemoveExpired(DateTimeOffset now)
    {
        foreach (var (network, times) in _taken)
        {
            times.RemoveAll(time => now - time >= Window);

            if (times.Count == 0)
            {
                _taken.Remove(network);
            }
        }
    }

    // One IPv6 customer usually has a whole /64 network, and could use a new address for every booking.
    private static IPAddress GetNetwork(IPAddress? address)
    {
        if (address is null)
        {
            return IPAddress.None;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            return address.MapToIPv4();
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return address;
        }

        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return new IPAddress(bytes);
    }
}
