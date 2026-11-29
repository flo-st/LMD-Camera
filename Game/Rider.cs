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

    private readonly BikeLocomotion _locomotion;
    private readonly VehicleLights? _lights;
    private readonly Vector2 _gameLampShake;
    private readonly List<(Rigidbody Body, RigidbodyInterpolation Interpolation)> _smoothedBodies = new();

    private Rider(Transform bike, Transform head, Transform center, BikeLocomotion locomotion)
    {
        Bike = bike;
        Head = head;
        Center = center;
        _locomotion = locomotion;
        _lights = bike.GetComponentInChildren<VehicleLights>(true);
        _gameLampShake = _lights == null ? Vector2.zero : _lights.m_rotationShake;
    }

    public Transform Bike { get; }
    public Transform Head { get; }
    public Transform Center { get; }
    public Transform? Ragdoll { get; private set; }
    public Transform? RagdollHead { get; private set; }
    public bool IsRagdolling { get; private set; }

    public bool IsAlive => Bike != null && Head != null && Center != null;

    public static Rider? Find()
    {
        var bike = GameObject.Find(BikeName);
        if (bike == null) return null;

        BikeLocomotion locomotion = bike.GetComponent<BikeLocomotion>();
        SkinnedMeshRenderer? riderMesh = FindRiderMesh(bike.transform);
        Transform? head = FindBone(riderMesh, HeadBoneName);
        Transform? center = FindBone(riderMesh, CenterBoneName);
        if (locomotion == null || riderMesh == null || head == null || center == null) return null;

        riderMesh.updateWhenOffscreen = true;

        return new Rider(bike.transform, head, center, locomotion);
    }

    public void Update(bool isRagdollSmoothed)
    {
        UpdateRagdoll();

        if (isRagdollSmoothed && Ragdoll != null) SmoothRagdoll(Ragdoll);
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
        IsRagdolling = _locomotion.prop_Boolean_2;

        if (!IsRagdolling)
        {
            ForgetRagdoll();
            return;
        }

        if (Ragdoll != null) return;

        ForgetRagdoll();

        Ragdoll = FindRagdoll();
        RagdollHead = Ragdoll == null ? null : FindBone(FindRiderMesh(Ragdoll), HeadBoneName);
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

    private static Transform? FindRagdoll()
    {
        var ragdoll = GameObject.Find(RagdollName);
        return ragdoll == null ? null : ragdoll.transform;
    }

    private static SkinnedMeshRenderer? FindRiderMesh(Transform root)
    {
        Transform mesh = root.Find(RiderMeshPath);
        return mesh == null ? null : mesh.GetComponent<SkinnedMeshRenderer>();
    }

    private static Transform? FindBone(SkinnedMeshRenderer? mesh, string name) =>
        mesh == null ? null : mesh.bones.FirstOrDefault(bone => bone != null && bone.name == name);
}
