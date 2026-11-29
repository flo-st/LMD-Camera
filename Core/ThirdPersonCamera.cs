using LmdCamera.Config;
using LmdCamera.Game;
using UnityEngine;

namespace LmdCamera.Core;

internal sealed class ThirdPersonCamera
{
    private const float MinLengthSquared = 1e-6f;
    private const float LookHeightMeters = 1f;
    private const float SoftVerticalLagMeters = 0.5f;
    private const float UprightMinUpY = 0.9f;
    private const float SpinCenterSmoothing = 1f;
    private const float RagdollSwitchSmoothing = 4f;
    private const float TrickMinSpeed = 1f;
    private const float TrickFullSpeed = 4f;
    private const float TeleportSpeed = 60f;
    private const float VelocitySmoothing = 8f;

    private readonly CameraSettings _settings;
    private readonly CameraViewSettings _view;
    private readonly GameCamera _camera;
    private readonly Rider _rider;

    private Vector3 _heading = Vector3.forward;
    private Vector3 _localSpinCenter;
    private float _focusHeight;
    private float _ragdollBlend;
    private Vector3 _lastPosition;
    private Vector3 _velocity;

    public ThirdPersonCamera(CameraSettings settings, GameCamera camera, Rider rider)
    {
        _settings = settings;
        _view = settings.ThirdPerson;
        _camera = camera;
        _rider = rider;

        Transform followed = rider.FollowedTransform;
        if (TryGetHeading(followed, out Vector3 heading)) _heading = heading;

        _localSpinCenter = followed.InverseTransformPoint(rider.FollowedCenter);
        _focusHeight = followed.position.y;
        _ragdollBlend = rider.IsRagdolling ? 1f : 0f;
        _lastPosition = followed.position;
    }

    public void Follow(float deltaTime)
    {
        Transform followed = _rider.FollowedTransform;
        Vector3 followedPosition = followed.position;
        bool isRagdolling = _rider.IsRagdolling;

        UpdateVelocity(followedPosition, deltaTime);

        if (!isRagdolling && TryGetHeading(followed, out Vector3 heading))
        {
            if (_settings.IsThirdPersonTrickMode) heading = GetTravelHeading(heading);

            float headingFactor = Smoothing.GetFactor(_settings.ThirdPersonHeadingSmoothing, deltaTime);
            _heading = Vector3.Slerp(_heading, heading, headingFactor);
        }

        if (!isRagdolling && followed.up.y > UprightMinUpY)
        {
            Vector3 center = followed.InverseTransformPoint(_rider.FollowedCenter);
            float centerFactor = Smoothing.GetFactor(SpinCenterSmoothing, deltaTime);
            _localSpinCenter = Vector3.Lerp(_localSpinCenter, center, centerFactor);
        }

        Vector3 spinCenter = followed.TransformPoint(_localSpinCenter) - Vector3.up * _localSpinCenter.y;
        float ragdollFactor = Smoothing.GetFactor(RagdollSwitchSmoothing, deltaTime);
        _ragdollBlend = Mathf.Lerp(_ragdollBlend, isRagdolling ? 1f : 0f, ragdollFactor);
        var target = Vector3.Lerp(spinCenter, followedPosition, _ragdollBlend);

        float verticalLag = (target.y - _focusHeight) / SoftVerticalLagMeters;
        float verticalSmoothing = _settings.ThirdPersonVerticalSmoothing * (1f + verticalLag * verticalLag);
        _focusHeight = Mathf.Lerp(_focusHeight, target.y, Smoothing.GetFactor(verticalSmoothing, deltaTime));

        Vector3 offset = Vector3.up * _view.Height + _heading * _view.Forward;
        Vector3 lookDirection = Vector3.up * LookHeightMeters - offset;
        var position = new Vector3(target.x, _focusHeight, target.z) + offset;
        Quaternion rotation = lookDirection.sqrMagnitude < MinLengthSquared
            ? _camera.Rotation
            : Quaternion.LookRotation(lookDirection, Vector3.up) * Quaternion.Euler(_view.Pitch, 0f, 0f);

        _camera.Place(position, rotation);
    }

    private void UpdateVelocity(Vector3 position, float deltaTime)
    {
        Vector3 moved = position - _lastPosition;
        _lastPosition = position;
        if (deltaTime <= 0f) return;

        var velocity = new Vector3(moved.x, 0f, moved.z) / deltaTime;

        if (velocity.sqrMagnitude > TeleportSpeed * TeleportSpeed)
        {
            _velocity = Vector3.zero;
            return;
        }

        _velocity = Vector3.Lerp(_velocity, velocity, Smoothing.GetFactor(VelocitySmoothing, deltaTime));
    }

    private Vector3 GetTravelHeading(Vector3 bikeHeading)
    {
        float speed = _velocity.magnitude;
        if (speed < TrickMinSpeed) return bikeHeading;

        float travelWeight = Mathf.InverseLerp(TrickMinSpeed, TrickFullSpeed, speed);
        Vector3 heading = Vector3.Slerp(bikeHeading, _velocity / speed, travelWeight);
        heading.y = 0f;
        return heading.sqrMagnitude < MinLengthSquared ? bikeHeading : heading.normalized;
    }

    private static bool TryGetHeading(Transform followed, out Vector3 heading)
    {
        heading = Vector3.Cross(followed.right, Vector3.up);
        if (heading.sqrMagnitude < MinLengthSquared) return false;

        heading.Normalize();
        return true;
    }
}
