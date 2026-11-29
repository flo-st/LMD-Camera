using LmdCamera.Config;
using LmdCamera.Game;
using MelonLoader;
using UnityEngine;

namespace LmdCamera.Core;

internal sealed class CameraController
{
    private const float RiderSearchIntervalSeconds = 0.5f;
    private const float RiderSettleSeconds = 1f;

    private readonly CameraSettings _settings;
    private readonly MelonLogger.Instance _log;
    private readonly TogetherSpectating? _spectating;

    private GameCamera? _camera;
    private Rider? _rider;
    private FirstPersonCamera? _firstPerson;
    private ThirdPersonCamera? _thirdPerson;
    private ViewMode _view;
    private bool _isViewOutdated;
    private bool _isGameCameraOff;
    private bool _isOnDrone;
    private float _nextSearchTime;
    private float _startTime;

    public CameraController(CameraSettings settings, MelonLogger.Instance log)
    {
        _settings = settings;
        _log = log;
        _spectating = TogetherSpectating.Find();
        _view = settings.LastView;
    }

    public void Update()
    {
        if (_settings.ReloadIfChanged()) _isViewOutdated = true;

        if (!Input.anyKeyDown) return;

        HandleViewKeys();
        if (_settings.AllowAdjustments) HandleAdjustmentKeys();
    }

    public void LateUpdate()
    {
        _spectating?.Refresh();

        if (_rider is not null && HasWatchedRiderChanged(_rider))
        {
            Release();
            TryFindRider();
        }

        if (_camera is null || _rider is null)
        {
            SearchRider();
            return;
        }

        if (!_camera.IsAlive || !_rider.IsAlive)
        {
            Release();
            return;
        }

        if (Time.unscaledTime < _startTime) return;

        UpdateShownView(_camera, _rider);

        _rider.Update(isRagdollSmoothed: _camera.View is not null);

        float deltaTime = Time.deltaTime;

        _firstPerson?.Follow(deltaTime);
        _thirdPerson?.Follow(deltaTime);
    }

    private void SearchRider()
    {
        float time = Time.unscaledTime;
        if (time < _nextSearchTime) return;

        _nextSearchTime = time + RiderSearchIntervalSeconds;
        if (TryFindRider()) _startTime = time + RiderSettleSeconds;
    }

    private bool TryFindRider()
    {
        _rider = FindFollowedRider();
        _camera = _rider is null ? null : GameCamera.Find();
        _isViewOutdated = true;
        return _camera is not null && _rider is not null;
    }

    private Rider? FindFollowedRider()
    {
        Transform? watchedBike = _spectating?.WatchedBike;
        if (_spectating is null || watchedBike == null) return Rider.FindOwn();

        return Rider.FindWatched(watchedBike, _spectating);
    }

    private bool HasWatchedRiderChanged(Rider rider)
    {
        if (_spectating is null) return false;

        Transform? watchedBike = _spectating.WatchedBike;
        return watchedBike == null ? rider.IsWatched : watchedBike != rider.Bike;
    }

    private void Release()
    {
        _firstPerson?.Stop();
        _firstPerson = null;
        _thirdPerson = null;

        _camera?.SetView(null);
        _camera = null;

        _rider?.Release();
        _rider = null;
    }

    private void UpdateShownView(GameCamera camera, Rider rider)
    {
        bool isGameCameraOff = camera.IsSwitchedOff;
        bool isOnDrone = rider.Drone != null;
        if (!_isViewOutdated && isGameCameraOff == _isGameCameraOff && isOnDrone == _isOnDrone) return;

        _isViewOutdated = false;
        _isGameCameraOff = isGameCameraOff;
        _isOnDrone = isOnDrone;

        ShowView(isGameCameraOff ? ViewMode.Default : _view, camera, rider);
    }

    private void ShowView(ViewMode view, GameCamera camera, Rider rider)
    {
        _firstPerson?.Stop();
        _firstPerson = null;
        _thirdPerson = null;

        camera.SetView(GetViewSettings(view));

        rider.SetLampShake(view == ViewMode.Default);

        if (view == ViewMode.FirstPerson) _firstPerson = new FirstPersonCamera(_settings, camera, rider);
        if (view == ViewMode.ThirdPerson) _thirdPerson = new ThirdPersonCamera(_settings, camera, rider);
    }

    private CameraViewSettings? GetViewSettings(ViewMode view) => view switch
    {
        ViewMode.FirstPerson => _settings.FirstPerson,
        ViewMode.ThirdPerson => _settings.ThirdPerson,
        _ => null,
    };

    private void HandleViewKeys()
    {
        ViewMode? view = ReadRequestedView();
        if (view is null || view == _view) return;

        _view = view.Value;
        _settings.LastView = _view;
        _isViewOutdated = true;

        _log.Msg($"View: {_view}");
    }

    private ViewMode? ReadRequestedView()
    {
        if (Input.GetKeyDown(_settings.FirstPersonKey)) return ViewMode.FirstPerson;
        if (Input.GetKeyDown(_settings.DefaultKey)) return ViewMode.Default;
        if (Input.GetKeyDown(_settings.ThirdPersonKey)) return ViewMode.ThirdPerson;

        return null;
    }

    private void HandleAdjustmentKeys()
    {
        CameraViewSettings? view = _camera?.View;
        if (view is null) return;

        int forwardSteps = ReadDirection(_settings.AdjustForwardKey, _settings.AdjustBackKey);
        int heightSteps = ReadDirection(_settings.AdjustUpKey, _settings.AdjustDownKey);
        int pitchSteps = ReadDirection(_settings.AdjustPitchDownKey, _settings.AdjustPitchUpKey);
        if (forwardSteps == 0 && heightSteps == 0 && pitchSteps == 0) return;

        view.Adjust(forwardSteps, heightSteps, pitchSteps);

        _settings.Save();
    }

    private static int ReadDirection(KeyCode positiveKey, KeyCode negativeKey) =>
        (Input.GetKeyDown(positiveKey) ? 1 : 0) - (Input.GetKeyDown(negativeKey) ? 1 : 0);
}
