using UnityEngine.EventSystems;
using UnityEngine.UI;

// Knapper i et bakre appvindu henter vinduet fram før handlingen utføres.
public class DesktopButton : Button
{
    public override void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            DesktopWindow window = GetComponentInParent<DesktopWindow>();
            if (window != null) window.BringToFront();
        }
        base.OnPointerDown(eventData);
    }
}
