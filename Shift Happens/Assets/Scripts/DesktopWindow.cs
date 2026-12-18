using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class DesktopWindow : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerDownHandler
{
    [SerializeField] private RectTransform titleBar;
    private RectTransform window;
    private RectTransform workspace;
    private Vector2 normalSize;
    private Vector2 normalPosition;
    private Vector2 dragOffset;
    private bool dragging;

    public bool IsOpen { get; private set; }
    public bool IsMinimized { get; private set; }
    public bool IsMaximized { get; private set; }

    public void SetTitleBar(RectTransform bar) => titleBar = bar;

    public void Open()
    {
        CacheLayout();
        IsOpen = true;
        IsMinimized = false;
        gameObject.SetActive(true);
        window.SetAsLastSibling();
        if (!IsMaximized) ClampToWorkspace();
    }

    public void BringToFront()
    {
        CacheLayout();
        window.SetAsLastSibling();
    }

    public void Minimize()
    {
        if (!IsOpen) return;
        // Programmet forblir åpent når vinduet skjules på oppgavelinjen.
        IsMinimized = true;
        gameObject.SetActive(false);
    }

    public void Close()
    {
        IsOpen = false;
        IsMinimized = false;
        gameObject.SetActive(false);
    }

    public void ToggleMaximize()
    {
        CacheLayout();
        if (!IsMaximized)
        {
            // Tar vare på normal plassering før vinduet fyller arbeidsområdet.
            normalSize = window.sizeDelta;
            normalPosition = window.anchoredPosition;
            window.anchorMin = Vector2.zero;
            window.anchorMax = Vector2.one;
            window.sizeDelta = new Vector2(-16f, -16f);
            window.anchoredPosition = Vector2.zero;
            IsMaximized = true;
        }
        else
        {
            window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
            window.sizeDelta = normalSize;
            window.anchoredPosition = normalPosition;
            IsMaximized = false;
            ClampToWorkspace();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        CacheLayout();
        window.SetAsLastSibling();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        CacheLayout();
        dragging = false;
        if (IsMaximized || eventData.button != PointerEventData.InputButton.Left || titleBar == null) return;
        if (!RectTransformUtility.RectangleContainsScreenPoint(titleBar, eventData.pressPosition, eventData.pressEventCamera)) return;

        // Vindusknappene skal ikke starte draing av tittellinjen.
        GameObject hit = eventData.pointerPressRaycast.gameObject;
        UnityEngine.UI.Button pressedButton = hit != null ? hit.GetComponentInParent<UnityEngine.UI.Button>() : null;
        if (pressedButton != null && pressedButton.transform.IsChildOf(transform)) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(workspace, eventData.position, eventData.pressEventCamera, out Vector2 point))
        {
            dragOffset = window.anchoredPosition - point;
            dragging = true;
            window.SetAsLastSibling();
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(workspace, eventData.position, eventData.pressEventCamera, out Vector2 point))
        {
            window.anchoredPosition = point + dragOffset;
            ClampToWorkspace();
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        dragging = false;
    }

    private void CacheLayout()
    {
        if (window != null) return;
        window = (RectTransform)transform;
        workspace = (RectTransform)transform.parent;
    }

    private void ClampToWorkspace()
    {
        if (workspace == null || workspace.rect.width <= 0f || workspace.rect.height <= 0f) return;

        // Holder hele vinduet på skjermen, også ved en mindre skjermoppløsning.
        window.sizeDelta = new Vector2(
            Mathf.Min(window.sizeDelta.x, Mathf.Max(100f, workspace.rect.width - 16f)),
            Mathf.Min(window.sizeDelta.y, Mathf.Max(100f, workspace.rect.height - 16f))
        );
        Vector2 limit = (workspace.rect.size - window.rect.size) * 0.5f;
        window.anchoredPosition = new Vector2(
            Mathf.Clamp(window.anchoredPosition.x, -Mathf.Max(0f, limit.x), Mathf.Max(0f, limit.x)),
            Mathf.Clamp(window.anchoredPosition.y, -Mathf.Max(0f, limit.y), Mathf.Max(0f, limit.y))
        );
    }
}
