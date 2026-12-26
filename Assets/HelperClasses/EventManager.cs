using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight, type-safe global event bus.
/// Listeners must unsubscribe symmetrically (OnEnable/OnDisable or
/// OnDestroy). Static state is reset automatically when entering play mode
/// so disabled domain reload cannot leak stale delegates between sessions.
/// </summary>
public static class EventManager
{
    private static readonly Dictionary<Type, Delegate> eventTable = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        eventTable.Clear();
    }

    public static void ListenEvent<T>(Action<T> listener) where T : IGameEvent
    {
        if (listener == null)
            return;

        Type type = typeof(T);
        eventTable[type] = eventTable.TryGetValue(type, out var existing)
            ? Delegate.Combine(existing, listener)
            : listener;
    }

    public static void StopListening<T>(Action<T> listener) where T : IGameEvent
    {
        if (listener == null)
            return;

        Type type = typeof(T);
        if (!eventTable.TryGetValue(type, out var existing))
            return;

        var remaining = Delegate.Remove(existing, listener);
        if (remaining == null)
            eventTable.Remove(type);
        else
            eventTable[type] = remaining;
    }

    public static void RaiseEvent<T>(T gameEvent) where T : IGameEvent
    {
        Type type = typeof(T);
        if (!eventTable.TryGetValue(type, out var existing))
            return;

        if (existing is Action<T> callback)
            callback.Invoke(gameEvent);
        else
            Debug.LogError($"[EventManager] Delegate type mismatch for event: {type.Name}");
    }

    /// <summary>Clears all subscriptions (useful for hard scene resets/tests).</summary>
    public static void ClearAll()
    {
        eventTable.Clear();
    }
}

public interface IGameEvent { }
