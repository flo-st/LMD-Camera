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
    private readonly Hud _hud = new();

    private GameCamera? _camera;
    private Rider? _rider;
    private FirstPersonCamera? _firstPerson;
    private ThirdPersonCamera? _thirdPerson;
    private ViewMode _selectedView;
    private ViewMode? _shownView;
    private bool _isOnDrone;
    private float _nextSearchTime;
    private float _viewStartTime;

    public CameraController(CameraSettings settings, MelonLogger.Instance log)
    {
        _settings = settings;
        _log = log;
        _spectating = TogetherSpectating.Find();
        _selectedView = settings.LastView;
    }

    public void Update()
    {
        if (_settings.ReloadIfChanged()) _shownView = null;

        if (!_settings.IsEnabled || !Input.anyKeyDown) return;

        HandleViewKeys();
        if (_settings.HasCameraAdjustments) HandleAdjustmentKeys();
    }

    public void LateUpdate()
    {
        if (!_settings.IsEnabled)
        {
            Disable();
            return;
        }

        _spectating?.Refresh();

        if (_rider is not null && HasWatchedRiderChanged(_rider))
        {
            Release();

            if (FindRiderAndCamera() is not { } found) return;

            (_rider, _camera) = found;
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

        if (Time.unscaledTime < _viewStartTime) return;

        _rider.Update(isRagdollSmoothed: _camera.View is not null);

        UpdateShownView(_camera, _rider);

        float deltaTime = Time.deltaTime;

        _firstPerson?.Follow(deltaTime);
        _thirdPerson?.Follow(deltaTime);
    }

    private void Disable()
    {
        if (_camera is not null || _rider is not null) Release();

        _hud.SetHidden(false);
    }

    private void SearchRider()
    {
        float time = Time.unscaledTime;
        if (time < _nextSearchTime) return;

        _nextSearchTime = time + RiderSearchIntervalSeconds;
        if (FindRiderAndCamera() is not { } found) return;

        (_rider, _camera) = found;
        _viewStartTime = time + RiderSettleSeconds;

        _hud.SetHidden(_settings.HasHudHiding);
    }

    private (Rider Rider, GameCamera Camera)? FindRiderAndCamera()
    {
        Rider? rider = FindFollowedRider();
        GameCamera? camera = rider is null ? null : GameCamera.Find();
        return rider is null || camera is null ? null : (rider, camera);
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
        StopFollowing();
        _shownView = null;

        _camera?.SetView(null);
        _camera = null;

        _rider?.Release();
        _rider = null;
    }

    private void UpdateShownView(GameCamera camera, Rider rider)
    {
        ViewMode view = camera.IsSwitchedOff ? ViewMode.Default : _selectedView;
        bool isOnDrone = rider.Drone != null;
        if (view == _shownView && isOnDrone == _isOnDrone) return;

        _shownView = view;
        _isOnDrone = isOnDrone;

        ShowView(view, camera, rider);
    }

    private void ShowView(ViewMode view, GameCamera camera, Rider rider)
    {
        StopFollowing();

        camera.SetView(GetViewSettings(view));

        _hud.SetHidden(_settings.HasHudHiding);

        rider.SetLampShake(view == ViewMode.Default);

        if (view == ViewMode.FirstPerson) _firstPerson = new FirstPersonCamera(_settings, camera, rider);
        if (view == ViewMode.ThirdPerson) _thirdPerson = new ThirdPersonCamera(_settings, camera, rider);
    }

    private void StopFollowing()
    {
        _firstPerson?.Stop();
        _firstPerson = null;
        _thirdPerson = null;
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
        if (view is null || view == _selectedView) return;

        _selectedView = view.Value;
        _settings.LastView = _selectedView;

        _log.Msg($"{_selectedView} view");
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
