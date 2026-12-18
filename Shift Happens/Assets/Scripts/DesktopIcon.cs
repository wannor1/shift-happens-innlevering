using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class DesktopIcon : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Graphic selection;
    [SerializeField] private UnityEvent openRequested = new UnityEvent();
    public UnityEvent OpenRequested => openRequested;

    public void SetSelection(Graphic highlight) => selection = highlight;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        // Ett klikk markerer ikonet; et dobbeltklikk åpner programmet.
        if (selection != null) selection.enabled = true;
        if (eventData.clickCount == 2) openRequested.Invoke();
    }

    public void Deselect()
    {
        if (selection != null) selection.enabled = false;
    }
}
