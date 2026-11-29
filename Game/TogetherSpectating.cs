using System.Reflection;
using UnityEngine;

namespace LmdCamera.Game;

internal sealed class TogetherSpectating
{
    private const string TypeName = "LmdTogether.Spectating, LMD-Together";
    private const string VersionName = "Version";
    private const int SupportedVersion = 1;

    private readonly Func<bool> _isWatching;
    private readonly Func<Transform?> _bike;
    private readonly Func<Transform?> _ragdoll;

    private TogetherSpectating(Func<bool> isWatching, Func<Transform?> bike, Func<Transform?> ragdoll)
    {
        _isWatching = isWatching;
        _bike = bike;
        _ragdoll = ragdoll;
    }

    public Transform? WatchedBike { get; private set; }
    public Transform? WatchedRagdoll { get; private set; }

    public static TogetherSpectating? Find()
    {
        try
        {
            Type? type = Type.GetType(TypeName);
            FieldInfo? version = type?.GetField(VersionName, BindingFlags.Public | BindingFlags.Static);
            if (type is null || version is not { IsLiteral: true }) return null;
            if (version.GetRawConstantValue() is not SupportedVersion) return null;

            Func<bool>? isWatching = FindGetter<bool>(type, "IsWatching");
            Func<Transform?>? bike = FindGetter<Transform?>(type, "Bike");
            Func<Transform?>? ragdoll = FindGetter<Transform?>(type, "Ragdoll");
            if (isWatching is null || bike is null || ragdoll is null) return null;

            return new TogetherSpectating(isWatching, bike, ragdoll);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public void Refresh()
    {
        bool isWatching = _isWatching();
        WatchedBike = isWatching ? _bike() : null;
        WatchedRagdoll = isWatching ? _ragdoll() : null;
    }

    private static Func<T>? FindGetter<T>(Type type, string name)
    {
        PropertyInfo? property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Static);
        if (property is null || property.PropertyType != typeof(T)) return null;

        return property.GetMethod?.CreateDelegate<Func<T>>();
    }
}
