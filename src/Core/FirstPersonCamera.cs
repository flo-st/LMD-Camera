using LmdCamera.Config;
using LmdCamera.Game;
using UnityEngine;

namespace LmdCamera.Core;

internal sealed class FirstPersonCamera
{
    private const float FlipStartUpY = 0.5f;
    private const float MinLengthSquared = 1e-6f;
    private const float FastSpinDegreesPerSecond = 100f;
    private const float SpinSpeedSmoothing = 3f;

    private readonly CameraSettings _settings;
    private readonly CameraViewSettings _view;
    private readonly GameCamera _camera;
    private readonly Rider _rider;
    private readonly RendererHiding _riderHiding;
    private readonly bool _isRagdollHidden;

    private Vector3 _headOffset;
    private Vector3 _bikeUp;
    private Vector3 _lastBikeUp;
    private Vector3 _forward;
    private float _spinDegreesPerSecond;
    private bool _hasFollowedBike;
    private bool _isOnRagdoll;
    private Quaternion _cameraRotationInHead;
    private Transform? _hiddenRagdoll;
    private RendererHiding? _ragdollHiding;

    public FirstPersonCamera(CameraSettings settings, GameCamera camera, Rider rider)
    {
        _settings = settings;
        _view = settings.FirstPerson;
        _camera = camera;
        _rider = rider;

        Transform? drone = rider.Drone;

        if (drone != null)
        {
            _riderHiding = RendererHiding.KeepShadowsOnly(drone);
        }
        else
        {
            _riderHiding = HideRider(rider.Bike);
            _isRagdollHidden = settings.IsFirstPersonRiderHidden || settings.IsFirstPersonImmersiveMode;
        }

        ResetFollowing();

        camera.Rendering += PrepareRender;
        camera.Rendered += RestoreAfterRender;
    }

    private Vector3 ViewOffset => new(0f, _view.Height, _view.Forward);

    public void Follow(float deltaTime)
    {
        UpdateRagdollHiding();

        _riderHiding.UpdateCollapsePoints();
        _ragdollHiding?.UpdateCollapsePoints();

        Transform? drone = _rider.Drone;

        if (drone != null)
        {
            _camera.Place(drone.position, drone.rotation);
            return;
        }

        Transform? ragdollHead = _rider.RagdollHead;

        if (_settings.IsFirstPersonImmersiveMode && ragdollHead != null)
        {
            FollowRagdollHead(ragdollHead, deltaTime);
            return;
        }

        if (_isOnRagdoll) ResetFollowing();

        FollowBike(deltaTime);
    }

    public void Stop()
    {
        _camera.Rendering -= PrepareRender;
        _camera.Rendered -= RestoreAfterRender;

        _riderHiding.Destroy();
        _ragdollHiding?.Destroy();
    }

    private void ResetFollowing()
    {
        Transform bike = _rider.Bike;
        _headOffset = bike.InverseTransformPoint(_rider.Head.position);
        _bikeUp = bike.up;
        _lastBikeUp = _bikeUp;
        _forward = bike.forward;
        _spinDegreesPerSecond = 0f;
        _hasFollowedBike = false;
        _isOnRagdoll = false;
    }

    private void FollowBike(float deltaTime)
    {
        Transform bike = _rider.Bike;
        Vector3 headOffset = bike.InverseTransformPoint(_rider.Head.position);
        float headFactor = Smoothing.GetFactor(_settings.FirstPersonHeadSmoothing, deltaTime);
        _headOffset = Vector3.Lerp(_headOffset, headOffset, headFactor);

        Vector3 bikeUp = bike.up;
        float flipCatchUp = UpdateFlipCatchUp(bikeUp, deltaTime);
        float tiltFactor = Smoothing.GetFactor(_settings.FirstPersonTiltSmoothing * flipCatchUp, deltaTime);
        _bikeUp = Vector3.Slerp(_bikeUp, bikeUp, tiltFactor);

        var forward = Vector3.Cross(bike.right, _bikeUp);
        if (forward.sqrMagnitude >= MinLengthSquared) _forward = forward;

        float rotationFactor = Smoothing.GetFactor(_settings.FirstPersonRotationSmoothing * flipCatchUp, deltaTime);
        Quaternion rotation = Quaternion.Slerp(_camera.Rotation, GetBikeLookRotation(), rotationFactor);

        _camera.Place(bike.TransformPoint(_headOffset + ViewOffset), rotation);

        _hasFollowedBike = true;
    }

    private Quaternion GetBikeLookRotation()
    {
        float flipAmount = Mathf.InverseLerp(FlipStartUpY, -1f, _bikeUp.y);
        var up = Vector3.Slerp(Vector3.up, _bikeUp, Mathf.Lerp(_settings.FirstPersonRoll, 1f, flipAmount));
        return Quaternion.LookRotation(_forward, up) * Quaternion.Euler(_view.Pitch, 0f, 0f);
    }

    private float UpdateFlipCatchUp(Vector3 bikeUp, float deltaTime)
    {
        if (deltaTime > 0f)
        {
            float degreesPerSecond = Vector3.Angle(_lastBikeUp, bikeUp) / deltaTime;
            float spinFactor = Smoothing.GetFactor(SpinSpeedSmoothing, deltaTime);
            _spinDegreesPerSecond = Mathf.Lerp(_spinDegreesPerSecond, degreesPerSecond, spinFactor);
        }

        _lastBikeUp = bikeUp;

        float fastSpin = MathF.Max(0f, _spinDegreesPerSecond / FastSpinDegreesPerSecond - 1f);
        return 1f + _settings.FirstPersonFlipCatchUp * fastSpin;
    }

    private void FollowRagdollHead(Transform head, float deltaTime)
    {
        if (!_isOnRagdoll)
        {
            Quaternion lookRotation = _hasFollowedBike ? _camera.Rotation : GetBikeLookRotation();
            _cameraRotationInHead = Quaternion.Inverse(_rider.Head.rotation) * lookRotation;
            _isOnRagdoll = true;
        }

        Quaternion targetRotation = head.rotation * _cameraRotationInHead;
        float rotationFactor = Smoothing.GetFactor(_settings.FirstPersonRotationSmoothing, deltaTime);

        PlaceOnHead(head, Quaternion.Slerp(_camera.Rotation, targetRotation, rotationFactor));
    }

    private void PlaceOnHead(Transform head, Quaternion rotation) =>
        _camera.Place(head.position + rotation * ViewOffset, rotation);

    private void UpdateRagdollHiding()
    {
        if (!_isRagdollHidden) return;

        Transform? ragdoll = _rider.Ragdoll;
        if (ragdoll == _hiddenRagdoll) return;

        _ragdollHiding?.Destroy();
        _ragdollHiding = ragdoll == null ? null : HideRider(ragdoll);
        _hiddenRagdoll = ragdoll;
    }

    private RendererHiding HideRider(Transform root) =>
        _settings.IsFirstPersonRiderHidden ? RendererHiding.HideEverything(root) : RendererHiding.HideHead(root);

    private void PrepareRender()
    {
        Transform? ragdollHead = _rider.RagdollHead;
        if (_isOnRagdoll && ragdollHead != null) PlaceOnHead(ragdollHead, _camera.Rotation);

        _riderHiding.SetHidden(true);
        _ragdollHiding?.SetHidden(true);
    }

    private void RestoreAfterRender()
    {
        _riderHiding.SetHidden(false);
        _ragdollHiding?.SetHidden(false);
    }
}
