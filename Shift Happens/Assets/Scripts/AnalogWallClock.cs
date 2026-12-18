using UnityEngine;

[DisallowMultipleComponent]
public class AnalogWallClock : MonoBehaviour
{
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private Transform hourHand;
    [SerializeField] private Transform minuteHand;

    private void LateUpdate()
    {
        // Begge veggklokkene leser den samme tiden som driver solen.
        if (cycle != null)
        {
            SetTime(cycle.Hour);
        }
    }

    public void SetTime(double hour)
    {
        // Negativ Z-rotasjon flytter viserne med klokken sett forfra.
        if (hourHand != null)
        {
            hourHand.localRotation = Quaternion.Euler(
                0f, 0f, -AnalogClockAngles.HourHandDegrees(hour)
            );
        }

        if (minuteHand != null)
        {
            minuteHand.localRotation = Quaternion.Euler(
                0f, 0f, -AnalogClockAngles.MinuteHandDegrees(hour)
            );
        }
    }
}
