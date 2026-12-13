using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppMegagon.Downhill.Vehicle;
using Il2CppMegagon.Downhill.Vehicle.Controller;
using UnityEngine;

namespace LmdCamera.Game;

internal sealed class Rider
{
    private const string BikeName = "Bike(Clone)";
    private const string RagdollName = "RagDoll(Clone)";
    private const string RiderMeshPath = "bike/mergedMesh";
    private const string HeadBoneName = "head_tip_BindJNT";
    private const string CenterBoneName = "cog_BindJNT";

    private readonly Transform _center;
    private readonly BikeLocomotion? _locomotion;
    private readonly TogetherSpectating? _spectating;
    private readonly VehicleLights? _lights;
    private readonly Vector2 _gameLampShake;
    private readonly List<(Rigidbody Body, RigidbodyInterpolation Interpolation)> _smoothedBodies = new();

    private Rider(
        Transform bike,
        Transform head,
        Transform center,
        BikeLocomotion? locomotion,
        TogetherSpectating? spectating)
    {
        Bike = bike;
        Head = head;
        _center = center;
        _locomotion = locomotion;
        _spectating = spectating;
        _lights = spectating is null ? bike.GetComponentInChildren<VehicleLights>(true) : null;
        _gameLampShake = _lights == null ? Vector2.zero : _lights.m_rotationShake;
    }

    public Transform Bike { get; }
    public Transform Head { get; }
    public Transform? Ragdoll { get; private set; }
    public Transform? RagdollHead { get; private set; }
    public bool IsRagdolling { get; private set; }

    public bool IsWatched => _spectating is not null;
    public Transform? Drone => _spectating?.WatchedDrone;
    public Transform FollowedTransform => Drone != null ? Drone : Bike;
    public Vector3 FollowedCenter => Drone != null ? Drone.position : _center.position;
    public bool IsAlive => Bike != null && Head != null && _center != null;

    public static Rider? FindOwn()
    {
        var bike = GameObject.Find(BikeName);
        if (bike == null) return null;

        BikeLocomotion locomotion = bike.GetComponent<BikeLocomotion>();
        return locomotion == null ? null : Create(bike.transform, locomotion, null);
    }

    public static Rider? FindWatched(Transform bike, TogetherSpectating spectating) => Create(bike, null, spectating);

    public void Update(bool isRagdollSmoothed)
    {
        UpdateRagdoll();

        if (isRagdollSmoothed && !IsWatched && Ragdoll != null) SmoothRagdoll(Ragdoll);
        else RestoreRagdollSmoothing();
    }

    public void SetLampShake(bool isShaking)
    {
        if (_lights != null) _lights.m_rotationShake = isShaking ? _gameLampShake : Vector2.zero;
    }

    public void Release()
    {
        RestoreRagdollSmoothing();
        SetLampShake(true);
    }

    private void UpdateRagdoll()
    {
        Transform? watchedRagdoll = _spectating?.WatchedRagdoll;
        IsRagdolling = _locomotion != null ? _locomotion.prop_Boolean_2 : watchedRagdoll != null;

        if (!IsRagdolling)
        {
            ForgetRagdoll();
            return;
        }

        if (Ragdoll != null) return;

        ForgetRagdoll();

        Ragdoll = watchedRagdoll != null ? watchedRagdoll : FindOwnRagdoll();
        SkinnedMeshRenderer? ragdollMesh = Ragdoll == null ? null : FindRiderMesh(Ragdoll);
        RagdollHead = ragdollMesh == null ? null : FindBone(ragdollMesh.bones, HeadBoneName);
    }

    private void ForgetRagdoll()
    {
        RestoreRagdollSmoothing();
        Ragdoll = null;
        RagdollHead = null;
    }

    private void SmoothRagdoll(Transform ragdoll)
    {
        if (_smoothedBodies.Count > 0) return;

        foreach (Rigidbody body in ragdoll.GetComponentsInChildren<Rigidbody>(true))
        {
            _smoothedBodies.Add((body, body.interpolation));
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    private void RestoreRagdollSmoothing()
    {
        foreach ((Rigidbody body, RigidbodyInterpolation interpolation) in _smoothedBodies)
        {
            if (body != null) body.interpolation = interpolation;
        }

        _smoothedBodies.Clear();
    }

    private static Transform? FindOwnRagdoll()
    {
        var ragdoll = GameObject.Find(RagdollName);
        return ragdoll == null ? null : ragdoll.transform;
    }

    private static Rider? Create(Transform bike, BikeLocomotion? locomotion, TogetherSpectating? spectating)
    {
        SkinnedMeshRenderer? riderMesh = FindRiderMesh(bike);
        if (riderMesh == null) return null;

        Il2CppReferenceArray<Transform> bones = riderMesh.bones;
        Transform? head = FindBone(bones, HeadBoneName);
        Transform? center = FindBone(bones, CenterBoneName);
        if (head == null || center == null) return null;

        if (spectating is null) riderMesh.updateWhenOffscreen = true;

        return new Rider(bike, head, center, locomotion, spectating);
    }

    private static SkinnedMeshRenderer? FindRiderMesh(Transform root)
    {
        Transform mesh = root.Find(RiderMeshPath);
        return mesh == null ? null : mesh.GetComponent<SkinnedMeshRenderer>();
    }

    private static Transform? FindBone(Il2CppReferenceArray<Transform> bones, string name) =>
        bones.FirstOrDefault(bone => bone != null && bone.name == name);
}
