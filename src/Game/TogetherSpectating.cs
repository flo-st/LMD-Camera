using System.Reflection;
using MelonLoader;
using UnityEngine;

namespace LmdCamera.Game;

internal sealed class TogetherSpectating
{
    private const string TypeName = "LmdTogether.Core.Spectating, LMD-Together";

    private readonly Func<bool> _isWatching;
    private readonly Func<Transform?> _bike;
    private readonly Func<Transform?> _ragdoll;
    private readonly Func<Transform?> _drone;

    private TogetherSpectating(
        Func<bool> isWatching,
        Func<Transform?> bike,
        Func<Transform?> ragdoll,
        Func<Transform?> drone)
    {
        _isWatching = isWatching;
        _bike = bike;
        _ragdoll = ragdoll;
        _drone = drone;
    }

    public Transform? WatchedBike { get; private set; }
    public Transform? WatchedRagdoll { get; private set; }
    public Transform? WatchedDrone { get; private set; }

    public static TogetherSpectating? Find()
    {
        var type = Type.GetType(TypeName);
        if (type is null) return null;

        Func<bool>? isWatching = FindGetter<bool>(type, "IsWatching");
        Func<Transform?>? bike = FindGetter<Transform?>(type, "Bike");
        Func<Transform?>? ragdoll = FindGetter<Transform?>(type, "Ragdoll");
        Func<Transform?>? drone = FindGetter<Transform?>(type, "Drone");
        if (isWatching is null || bike is null || ragdoll is null || drone is null)
        {
            MelonLogger.Warning("LMD-Together version unsupported, spectating off");
            return null;
        }

        return new TogetherSpectating(isWatching, bike, ragdoll, drone);
    }

    public void Refresh()
    {
        bool isWatching = _isWatching();
        WatchedBike = isWatching ? _bike() : null;
        WatchedRagdoll = isWatching ? _ragdoll() : null;
        WatchedDrone = isWatching ? _drone() : null;
    }

    private static Func<T>? FindGetter<T>(Type type, string name)
    {
        PropertyInfo? property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Static);
        if (property is null || property.PropertyType != typeof(T)) return null;

        return property.GetMethod?.CreateDelegate<Func<T>>();
    }
}
