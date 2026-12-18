using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class GameClockDisplay : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private TMP_Text clockText;

    private int lastMinute = -1;

    private void OnEnable()
    {
        lastMinute = -1;

        // Skjuler den tidligere HUD-klokken og beholder visninger inne i verdenen.
        if (clockText != null)
        {
            Canvas canvas = clockText.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.renderMode != RenderMode.WorldSpace)
            {
                clockText.gameObject.SetActive(false);
                if (canvas.name == "Day Night HUD")
                {
                    canvas.gameObject.SetActive(false);
                }
            }
        }
    }

    private void LateUpdate()
    {
        if (cycle == null || clockText == null)
        {
            return;
        }

        // Veggklokken viser bare klokkeslettet og oppdateres ved et nytt minutt.
        int minute = cycle.MinuteOfDay;
        if (minute == lastMinute)
        {
            return;
        }

        lastMinute = minute;
        clockText.text = $"{minute / 60:00}:{minute % 60:00}";
    }
}
