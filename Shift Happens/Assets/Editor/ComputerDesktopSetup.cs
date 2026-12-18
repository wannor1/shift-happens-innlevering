using UnityEditor;
using UnityEngine;

public static class ComputerDesktopSetup
{
    // Begge eksisterende menypunkter kobler scenen til samme Shift OS-grensesnitt.
    [MenuItem("Datamaskin/Sett opp desktop")]
    public static void SetUp() => ShiftGameplaySetup.SetUp();

    [MenuItem("Datamaskin/Oppdater desktop-utseende")]
    public static void UpdateAppearance() => ShiftGameplaySetup.SetUp();

    [MenuItem("Datamaskin/Test/Åpne PC i Play Mode")]
    public static void OpenForTesting()
    {
        var session = Object.FindFirstObjectByType<ShiftSession>();
        if (!Application.isPlaying || session == null)
        {
            Debug.LogWarning("Start Play Mode og velg Nytt spill før PC-en åpnes.");
            return;
        }
        session.TestOpenComputer();
    }
}
