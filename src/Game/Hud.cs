using Il2CppMegagon.Downhill.UI.Screens;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LmdCamera.Game;

internal sealed class Hud
{
    private const float SearchIntervalSeconds = 0.5f;

    private CanvasGroup? _cover;
    private float _nextSearchTime;

    public void SetHidden(bool isHidden)
    {
        if (!isHidden)
        {
            RemoveCover();
            return;
        }

        if (_cover != null) return;

        float time = Time.unscaledTime;
        if (time < _nextSearchTime) return;

        _nextSearchTime = time + SearchIntervalSeconds;
        var screen = Object.FindObjectOfType<PlayScreen>();
        if (screen == null) return;

        _cover = screen.gameObject.AddComponent<CanvasGroup>();
        _cover.alpha = 0f;
        _cover.blocksRaycasts = false;
    }

    private void RemoveCover()
    {
        if (_cover != null) Object.Destroy(_cover);

        _cover = null;
    }
}
