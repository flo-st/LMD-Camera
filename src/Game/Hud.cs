using Il2CppMegagon.Downhill.UI.Screens;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LmdCamera.Game;

internal sealed class Hud
{
    private CanvasGroup? _cover;

    public bool IsHidden { get; private set; }

    public void Toggle()
    {
        IsHidden = !IsHidden;
        if (IsHidden) Refresh();
        else RemoveCover();
    }

    public void Refresh()
    {
        if (!IsHidden || _cover != null) return;

        var screen = Object.FindObjectOfType<PlayScreen>();
        if (screen == null || screen.GetComponent<CanvasGroup>() != null) return;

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
