using LabApi.Features.Wrappers;

namespace SkeletonOverhaul.Modules;

internal abstract class PlayerItemLookup
{
    internal static event Action<Player>? OnPlayerLeft;

    internal static void InvokePlayerLeft(Player player)
    {
        OnPlayerLeft?.Invoke(player);
    }
}

internal sealed class PlayerItemLookup<T> : PlayerItemLookup, IDisposable
{
    private readonly Dictionary<string, T> _lookup = new(StringComparer.Ordinal);
    private bool _disposed;

    public PlayerItemLookup()
    {
        OnPlayerLeft += Remove;
    }

    internal T? Get(Player player)
    {
        if (player == null || player.IsDestroyed)
            return default;

        return _lookup.TryGetValue(player.UserId, out var item) ? item : default;
    }

    internal bool TryGet(Player player, out T item)
    {
        if (player == null || player.IsDestroyed)
        {
            item = default!;
            return false;
        }

        return _lookup.TryGetValue(player.UserId, out item);
    }

    internal void Add(Player player, T item)
    {
        if (player == null || player.IsDestroyed || item == null)
            return;

        _lookup[player.UserId] = item;
    }

    internal void Remove(Player player)
    {
        if (player == null || player.IsDestroyed)
            return;

        _lookup.Remove(player.UserId);
    }

    internal bool Contains(Player player)
    {
        if (player == null)
            return false;

        return _lookup.ContainsKey(player.UserId);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        OnPlayerLeft -= Remove;
        _lookup.Clear();
    }

    internal T? this[Player player]
    {
        get => Get(player);
        set { if (value is null) Remove(player); else Add(player, value); }
    }
}