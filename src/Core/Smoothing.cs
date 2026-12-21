namespace LmdCamera.Core;

internal static class Smoothing
{
    public static float GetFactor(float rate, float deltaTime) =>
        rate > 0f ? 1f - MathF.Exp(-rate * deltaTime) : 1f;
}
