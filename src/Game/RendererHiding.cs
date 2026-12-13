using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LmdCamera.Game;

internal sealed class RendererHiding
{
    private const string NeckBoneName = "neck_BindJNT";
    private const string CosmeticPrefix = "rider_";

    private static readonly HashSet<string> VisibleBones = new()
    {
        "root_BindJNT", "cog_BindJNT", "handlebar_BindJNT", "pedal_BindJNT", "back_suspension_BindJNT",
        "wheel_front_axis_BindJNT", "wheel_front_spin_BindJNT", "wheel_back_axis_BindJNT", "wheel_back_spin_BindJNT",
        "spine_1_BindJNT", "spine_2_BindJNT", "spine_3_BindJNT",
        "hip_L_BindJNT", "hip_R_BindJNT", "knee_L_BindJNT", "knee_R_BindJNT",
        "ankle_L_BindJNT", "ankle_R_BindJNT", "toe_L_BindJNT", "toe_R_BindJNT",
        "shoulder_L_BindJNT", "shoulder_R_BindJNT", "elbow_L_BindJNT", "elbow_R_BindJNT",
        "hand_L_BindJNT", "hand_R_BindJNT", "finger_L_BindJNT", "finger_R_BindJNT",
    };

    private readonly GameObject _holder = new("LMD-Camera Hidden Rider");
    private readonly MaterialPropertyBlock _properties = new();
    private readonly List<(Renderer Renderer, bool IsOff)> _hiddenRenderers = new();
    private readonly List<(Renderer Renderer, ShadowCastingMode Mode)> _shadowOnlyRenderers = new();
    private readonly List<(SkinnedMeshRenderer Copy, SkinnedMeshRenderer Source, GameObject Owner)> _copies = new();
    private readonly List<(Transform Point, Transform Anchor)> _collapsePoints = new();

    private RendererHiding()
    {
    }

    public static RendererHiding HideEverything(Transform root)
    {
        var hiding = new RendererHiding();

        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.TryCast<MeshRenderer>() != null || renderer.TryCast<SkinnedMeshRenderer>() != null)
            {
                hiding._hiddenRenderers.Add((renderer, renderer.forceRenderingOff));
            }
        }

        return hiding;
    }

    public static RendererHiding HideHead(Transform root)
    {
        var hiding = new RendererHiding();
        hiding.AddHeadlessCopies(root);
        hiding.UpdateCollapsePoints();
        return hiding;
    }

    public static RendererHiding KeepShadowsOnly(Transform root)
    {
        var hiding = new RendererHiding();

        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.shadowCastingMode == ShadowCastingMode.Off)
            {
                hiding._hiddenRenderers.Add((renderer, renderer.forceRenderingOff));
            }
            else
            {
                hiding._shadowOnlyRenderers.Add((renderer, renderer.shadowCastingMode));
            }
        }

        return hiding;
    }

    public void UpdateCollapsePoints()
    {
        foreach ((Transform point, Transform anchor) in _collapsePoints)
        {
            point.position = anchor.position;
        }
    }

    public void SetHidden(bool isHidden)
    {
        foreach ((Renderer renderer, bool isOff) in _hiddenRenderers)
        {
            if (renderer != null) renderer.forceRenderingOff = isHidden || isOff;
        }

        foreach ((Renderer renderer, ShadowCastingMode mode) in _shadowOnlyRenderers)
        {
            if (renderer != null) renderer.shadowCastingMode = isHidden ? ShadowCastingMode.ShadowsOnly : mode;
        }

        foreach ((SkinnedMeshRenderer copy, SkinnedMeshRenderer source, GameObject owner) in _copies)
        {
            if (copy == null || source == null) continue;

            bool isCopyShown = isHidden && source.enabled && owner.activeInHierarchy;

            if (isCopyShown)
            {
                source.GetPropertyBlock(_properties);
                copy.SetPropertyBlock(_properties);
            }

            copy.forceRenderingOff = !isCopyShown;
        }
    }

    public void Destroy() => Object.Destroy(_holder);

    private void AddHeadlessCopies(Transform root)
    {
        var collapsePoints = new Dictionary<IntPtr, Transform>();

        foreach (SkinnedMeshRenderer mesh in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (mesh.bones.Any(bone => bone is { name: NeckBoneName }))
            {
                _copies.Add((CreateHeadlessCopy(mesh, collapsePoints), mesh, mesh.gameObject));
            }
        }

        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (IsCosmetic(renderer.transform, root) || _copies.Any(copy => copy.Source.Pointer == renderer.Pointer))
            {
                _shadowOnlyRenderers.Add((renderer, renderer.shadowCastingMode));
            }
        }
    }

    private SkinnedMeshRenderer CreateHeadlessCopy(SkinnedMeshRenderer source, Dictionary<IntPtr, Transform> points)
    {
        Il2CppReferenceArray<Transform> bones = source.bones;
        Vector3[] bindPositions = GetBindPositions(source.sharedMesh, bones.Length);
        bool[] isVisible = GetVisibleBones(bones);
        var copyBones = new Il2CppReferenceArray<Transform>(bones.Length);

        for (var i = 0; i < bones.Length; i++)
        {
            Transform bone = bones[i];
            copyBones[i] = bone;
            if (bone == null || isVisible[i]) continue;

            Transform anchor = FindClosestVisibleBone(i, bones, isVisible, bindPositions);
            copyBones[i] = GetCollapsePoint(anchor, points);
        }

        SkinnedMeshRenderer copy = new GameObject(source.name).AddComponent<SkinnedMeshRenderer>();
        copy.transform.SetParent(_holder.transform, false);
        copy.sharedMesh = source.sharedMesh;
        copy.sharedMaterials = source.sharedMaterials;
        copy.rootBone = source.rootBone;
        copy.bones = copyBones;
        copy.updateWhenOffscreen = true;
        copy.shadowCastingMode = ShadowCastingMode.Off;
        copy.forceRenderingOff = true;
        return copy;
    }

    private Transform GetCollapsePoint(Transform anchor, Dictionary<IntPtr, Transform> points)
    {
        if (points.TryGetValue(anchor.Pointer, out Transform? point)) return point;

        point = new GameObject("CollapsedPart").transform;
        point.SetParent(_holder.transform, false);
        point.localScale = Vector3.zero;

        points[anchor.Pointer] = point;
        _collapsePoints.Add((point, anchor));

        return point;
    }

    private static bool[] GetVisibleBones(Il2CppReferenceArray<Transform> bones)
    {
        var isVisible = new bool[bones.Length];

        for (var i = 0; i < bones.Length; i++)
        {
            Transform bone = bones[i];
            isVisible[i] = bone != null && VisibleBones.Contains(bone.name);
        }

        return isVisible;
    }

    private static Transform FindClosestVisibleBone(
        int boneIndex,
        Il2CppReferenceArray<Transform> bones,
        bool[] isVisible,
        Vector3[] bindPositions)
    {
        Transform closest = bones[boneIndex];
        float closestDistance = float.MaxValue;

        for (var i = 0; i < bones.Length; i++)
        {
            if (!isVisible[i]) continue;

            float distance = (bindPositions[i] - bindPositions[boneIndex]).sqrMagnitude;
            if (distance >= closestDistance) continue;

            closest = bones[i];
            closestDistance = distance;
        }

        return closest;
    }

    private static Vector3[] GetBindPositions(Mesh mesh, int boneCount)
    {
        Il2CppStructArray<Matrix4x4> bindPoses = mesh.bindposes;
        var positions = new Vector3[boneCount];

        for (var i = 0; i < boneCount && i < bindPoses.Length; i++)
        {
            positions[i] = bindPoses[i].inverse.MultiplyPoint3x4(Vector3.zero);
        }

        return positions;
    }

    private static bool IsCosmetic(Transform transform, Transform root)
    {
        Transform current = transform;

        while (current != null && current != root)
        {
            if (current.name.StartsWith(CosmeticPrefix)) return true;

            current = current.parent;
        }

        return false;
    }
}
