
using LabApi.Features.Wrappers;

namespace SkeletonOverhaul.Modules;

/// <summary>
/// Provides a shared player leave event for player associated item lookups.
/// </summary>
internal abstract class PlayerItemLookup
{
    /// <summary>
    /// Occurs when a player leaves, allowing associated lookup entries to be removed.
    /// </summary>
    internal static event Action<Player>? OnPlayerLeft;

    /// <summary>
    /// Invokes the player left event for the specified player.
    /// </summary>
    /// <param name="player">The player who left.</param>
    internal static void InvokePlayerLeft(Player player)
    {
        OnPlayerLeft?.Invoke(player);
    }
}

/// <summary>
/// Maintains a lookup of items associated with players, automatically removing entries when players leave.
/// </summary>
/// <typeparam name="T">The type of item associated with each player.</typeparam>
internal sealed class PlayerItemLookup<T> : PlayerItemLookup, IDisposable
{
    /// <summary>
    /// Stores items indexed by their associated player user IDs.
    /// </summary>
    private readonly Dictionary<string, T> _lookup = new(StringComparer.Ordinal);

    /// <summary>
    /// Indicates whether this lookup has been disposed.
    /// </summary>
    private bool _disposed;

    /// <summary>
    /// Initializes a new player item lookup and subscribes to player leave notifications.
    /// </summary>
    public PlayerItemLookup()
    {
        OnPlayerLeft += Remove;
    }

    /// <summary>
    /// Gets the item associated with the specified player.
    /// </summary>
    /// <param name="player">The player whose associated item is being retrieved.</param>
    /// <returns>The associated item, or the default value if the player is invalid or no item exists.</returns>
    internal T? Get(Player player)
    {
        if (player == null || player.IsDestroyed)
            return default;

        return _lookup.TryGetValue(player.UserId, out var item) ? item : default;
    }

    /// <summary>
    /// Attempts to retrieve the item associated with the specified player.
    /// </summary>
    /// <param name="player">The player whose associated item is being retrieved.</param>
    /// <param name="item">When successful, contains the associated item; otherwise, the default value.</param>
    /// <returns><see langword="true"/> if an item exists for the player; otherwise, <see langword="false"/>.</returns>
    internal bool TryGet(Player player, out T item)
    {
        if (player == null || player.IsDestroyed)
        {
            item = default!;
            return false;
        }

        return _lookup.TryGetValue(player.UserId, out item);
    }

    /// <summary>
    /// Associates an item with the specified player, replacing any existing entry.
    /// </summary>
    /// <param name="player">The player to associate the item with.</param>
    /// <param name="item">The item to associate with the player.</param>
    internal void Add(Player player, T item)
    {
        if (player == null || player.IsDestroyed || item == null)
            return;

        _lookup[player.UserId] = item;
    }

    /// <summary>
    /// Removes the item associated with the specified player.
    /// </summary>
    /// <param name="player">The player whose associated item should be removed.</param>
    internal void Remove(Player player)
    {
        if (player == null || player.IsDestroyed)
            return;

        _lookup.Remove(player.UserId);
    }

    /// <summary>
    /// Determines whether an item is associated with the specified player.
    /// </summary>
    /// <param name="player">The player to check.</param>
    /// <returns><see langword="true"/> if an entry exists for the player; otherwise, <see langword="false"/>.</returns>
    internal bool Contains(Player player)
    {
        if (player == null)
            return false;

        return _lookup.ContainsKey(player.UserId);
    }

    /// <summary>
    /// Unsubscribes from player leave notifications and clears all stored entries.
    /// </summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        OnPlayerLeft -= Remove;
        _lookup.Clear();
    }

    /// <summary>
    /// Gets or sets the item associated with the specified player.
    /// Assigning <see langword="null"/> removes the associated entry.
    /// </summary>
    /// <param name="player">The player whose associated item is being accessed.</param>
    /// <returns>The associated item, or the default value if no item exists.</returns>
    internal T? this[Player player]
    {
        get => Get(player);
        set { if (value is null) Remove(player); else Add(player, value); }
    }
}
