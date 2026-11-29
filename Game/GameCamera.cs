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

    private float _gameFieldOfView;
    private float _gameNearClipPlane;

    private GameCamera(Camera camera, PlayCamera playCamera)
    {
        _camera = camera;
        _playCamera = playCamera;
        _cameraObject = camera.gameObject;
        _transform = camera.transform;
        _beforeRender = DelegateSupport.ConvertDelegate<Camera.CameraCallback>(new Action<Camera>(RaiseRendering));
        _afterRender = DelegateSupport.ConvertDelegate<Camera.CameraCallback>(new Action<Camera>(RaiseRendered));
    }

    public event Action? Rendering;

    public event Action? Rendered;

    public CameraViewSettings? View { get; private set; }
    public Quaternion Rotation => _transform.rotation;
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
        if (_camera == null || _playCamera == null) return;

        if (_playCamera.enabled)
        {
            _gameFieldOfView = _camera.fieldOfView;
            _gameNearClipPlane = _camera.nearClipPlane;
        }

        _camera.fieldOfView = view?.FieldOfView ?? _gameFieldOfView;
        _camera.nearClipPlane = view?.NearClipPlane ?? _gameNearClipPlane;

        _playCamera.enabled = view is null;
    }

    public void Place(Vector3 position, Quaternion rotation) => _transform.SetPositionAndRotation(position, rotation);

    private void AddCallbacks()
    {
        Camera.onPreCull = Il2CppSystem.Delegate.Combine(Camera.onPreCull, _beforeRender)
            .Cast<Camera.CameraCallback>();
        Camera.onPostRender = Il2CppSystem.Delegate.Combine(Camera.onPostRender, _afterRender)
            .Cast<Camera.CameraCallback>();
    }

    private void RemoveCallbacks()
    {
        Camera.onPreCull = Il2CppSystem.Delegate.Remove(Camera.onPreCull, _beforeRender)
            ?.Cast<Camera.CameraCallback>();
        Camera.onPostRender = Il2CppSystem.Delegate.Remove(Camera.onPostRender, _afterRender)
            ?.Cast<Camera.CameraCallback>();
    }

    private void RaiseRendering(Camera camera)
    {
        if (camera.Pointer == _camera.Pointer) Rendering?.Invoke();
    }

    private void RaiseRendered(Camera camera)
    {
        if (camera.Pointer == _camera.Pointer) Rendered?.Invoke();
    }
}
