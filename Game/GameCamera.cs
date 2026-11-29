using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppMegagon.Downhill.Cameras;
using LmdCamera.Config;
using UnityEngine;

namespace LmdCamera.Game;

internal sealed class GameCamera
{
    private const string PlayCameraName = "PlayCamera(Clone)";

    private readonly Camera _camera;
    private readonly PlayCamera _playCamera;
    private readonly GameObject _cameraObject;
    private readonly Transform _transform;
    private readonly Camera.CameraCallback? _beforeRender;
    private readonly Camera.CameraCallback? _afterRender;
    private readonly Action _applyView;

    private Vector3 _position;
    private Quaternion _rotation;
    private bool _hasPose;
    private bool _isGameLensSaved;
    private float _gameFieldOfView;
    private float _gameNearClipPlane;

    private GameCamera(Camera camera, PlayCamera playCamera)
    {
        _camera = camera;
        _playCamera = playCamera;
        _cameraObject = camera.gameObject;
        _transform = camera.transform;
        _beforeRender = DelegateSupport.ConvertDelegate<Camera.CameraCallback>(new Action<Camera>(PlaceBeforeRender));
        _afterRender = DelegateSupport.ConvertDelegate<Camera.CameraCallback>(new Action<Camera>(RestoreAfterRender));
        _applyView = ApplyView;
    }

    private static event Action? PlayCameraUpdated;

    public event Action? Rendering;

    public event Action? Rendered;

    public CameraViewSettings? View { get; private set; }
    public Quaternion Rotation => _hasPose ? _rotation : _transform.rotation;
    public bool IsSwitchedOff => !_playCamera.enabled;
    public bool IsAlive => _cameraObject != null && _cameraObject.activeInHierarchy;

    public static GameCamera? Find()
    {
        var cameraObject = GameObject.Find(PlayCameraName);
        if (cameraObject == null) return null;

        Camera camera = cameraObject.GetComponent<Camera>();
        PlayCamera playCamera = cameraObject.GetComponent<PlayCamera>();
        return camera == null || playCamera == null ? null : new GameCamera(camera, playCamera);
    }

    public void SetView(CameraViewSettings? view)
    {
        if (view is not null && View is null) AddCallbacks();
        if (view is null && View is not null) RemoveCallbacks();

        View = view;
        if (view is not null) return;

        _hasPose = false;

        RestoreGameLens();
    }

    public void Place(Vector3 position, Quaternion rotation)
    {
        _position = position;
        _rotation = rotation;
        _hasPose = true;

        _transform.SetPositionAndRotation(position, rotation);
    }

    private void AddCallbacks()
    {
        PlayCameraUpdated += _applyView;

        Camera.onPreCull = Il2CppSystem.Delegate.Combine(Camera.onPreCull, _beforeRender)
            .Cast<Camera.CameraCallback>();
        Camera.onPostRender = Il2CppSystem.Delegate.Combine(Camera.onPostRender, _afterRender)
            .Cast<Camera.CameraCallback>();
    }

    private void RemoveCallbacks()
    {
        PlayCameraUpdated -= _applyView;

        Camera.onPreCull = Il2CppSystem.Delegate.Remove(Camera.onPreCull, _beforeRender)
            ?.Cast<Camera.CameraCallback>();
        Camera.onPostRender = Il2CppSystem.Delegate.Remove(Camera.onPostRender, _afterRender)
            ?.Cast<Camera.CameraCallback>();
    }

    private void ApplyView()
    {
        if (View is null || _camera == null) return;

        if (_hasPose) _transform.SetPositionAndRotation(_position, _rotation);

        if (!_isGameLensSaved)
        {
            _gameFieldOfView = _camera.fieldOfView;
            _gameNearClipPlane = _camera.nearClipPlane;
            _isGameLensSaved = true;
        }

        _camera.fieldOfView = View.FieldOfView;
        _camera.nearClipPlane = View.NearClipPlane;
    }

    private void PlaceBeforeRender(Camera camera)
    {
        if (camera.Pointer != _camera.Pointer) return;

        if (_hasPose) _transform.SetPositionAndRotation(_position, _rotation);

        Rendering?.Invoke();
    }

    private void RestoreAfterRender(Camera camera)
    {
        if (camera.Pointer != _camera.Pointer) return;

        Rendered?.Invoke();
        RestoreGameLens();
    }

    private void RestoreGameLens()
    {
        if (!_isGameLensSaved || _camera == null) return;

        _camera.fieldOfView = _gameFieldOfView;
        _camera.nearClipPlane = _gameNearClipPlane;

        _isGameLensSaved = false;
    }

    [HarmonyPatch(typeof(PlayCamera), "LateUpdate")]
    private static class PlayCameraPatch
    {
        private static void Postfix() => PlayCameraUpdated?.Invoke();
    }
}
