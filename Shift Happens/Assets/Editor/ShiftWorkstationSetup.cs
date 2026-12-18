using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ShiftWorkstationSetup
{
    private const int StationCount = 22;
    private const string StationPrefix = "Arbeidsstasjon ";
    private const string StagingName = "Arbeidsstasjoner til plassering";

    [MenuItem("Shift Happens/Legg inn 22 arbeidsstasjoner")]
    public static void AddMissing()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();
        ShiftSession[] sessions = roots.SelectMany(root => root.GetComponentsInChildren<ShiftSession>(true)).ToArray();
        var stations = roots.SelectMany(root => root.GetComponentsInChildren<ShiftTarget>(true))
            .Where(target => target.Point == EquipmentPoint.Workstation).ToList();
        if (sessions.Length != 1 || stations.Count == 0)
        {
            Debug.LogWarning("Scenen må ha én ShiftSession og en eksisterende arbeidsstasjon som mal.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Legg inn arbeidsstasjoner");
        GameObject staging = roots.FirstOrDefault(root => root.name == StagingName);
        ShiftTarget template = stations.Find(target => ReadStationNumber(target.name, true) == 1) ?? stations[0];
        var numbered = new Dictionary<int, ShiftTarget>();
        var unnumbered = new Queue<ShiftTarget>();

        // Reserver eksisterende tall først. Stasjoner med bokstaver får tilsvarende nummer.
        foreach (ShiftTarget station in stations.OrderByDescending(target => ReadStationNumber(target.name, false) != 0))
        {
            int number = ReadStationNumber(station.name, true);
            if (number == 0 || !numbered.TryAdd(number, station)) unnumbered.Enqueue(station);
        }

        for (int number = 1, added = 0; number <= StationCount; number++)
        {
            if (!numbered.TryGetValue(number, out ShiftTarget station))
            {
                if (unnumbered.Count > 0) station = unnumbered.Dequeue();
                else
                {
                    if (staging == null)
                    {
                        staging = new GameObject(StagingName);
                        staging.transform.position = template.transform.position;
                        staging.SetActive(false);
                        Undo.RegisterCreatedObjectUndo(staging, "Lag gruppe for plassering");
                    }
                    station = CopyStation(template, staging.transform, added++);
                    stations.Add(station);
                }
            }
            NumberStation(station, number);
        }

        // Eksisterende målreferanser blir stående. Kun manglende stasjoner kobles til.
        var settings = new SerializedObject(sessions[0]);
        SerializedProperty targets = settings.FindProperty("targets");
        var registered = new HashSet<ShiftTarget>();
        for (int index = 0; index < targets.arraySize; index++)
            registered.Add(targets.GetArrayElementAtIndex(index).objectReferenceValue as ShiftTarget);
        foreach (ShiftTarget station in stations)
        {
            if (!registered.Add(station)) continue;
            int index = targets.arraySize;
            targets.arraySize++;
            targets.GetArrayElementAtIndex(index).objectReferenceValue = station;
        }
        settings.ApplyModifiedProperties();
        Undo.CollapseUndoOperations(undo);
        if (staging != null) Selection.activeGameObject = staging;
        Debug.Log($"{stations.Count} arbeidsstasjoner er registrert. Dra stasjonene ut av «{StagingName}» når du plasserer dem.", sessions[0]);
    }

    private static int ReadStationNumber(string name, bool includeLegacyLetters)
    {
        if (!name.StartsWith(StationPrefix, StringComparison.Ordinal)) return 0;
        string value = name.Substring(StationPrefix.Length);
        if (int.TryParse(value, out int number) && number >= 1 && number <= StationCount) return number;
        if (includeLegacyLetters && value.Length == 1 && value[0] >= 'A' && value[0] < 'A' + StationCount)
            return value[0] - 'A' + 1;
        return 0;
    }

    private static ShiftTarget CopyStation(ShiftTarget template, Transform staging, int index)
    {
        // Kopierer modellen, skiltet og siktepunktet fra den eksisterende stasjonen.
        ShiftTarget copy = UnityEngine.Object.Instantiate(template, staging, false);
        Undo.RegisterCreatedObjectUndo(copy.gameObject, "Kopier arbeidsstasjon");
        copy.transform.localPosition = new Vector3(0.75f * (index % 7), 0f, 0.75f * (index / 7));
        copy.Configure(EquipmentPoint.Workstation, "", template.transform.InverseTransformPoint(template.Anchor));
        copy.gameObject.SetActive(true);
        return copy;
    }

    private static void NumberStation(ShiftTarget station, int number)
    {
        string name = StationPrefix + number;
        string location = station.Location ?? "";
        int separator = location.IndexOf('·');
        string room = separator >= 0 ? location.Substring(separator + 1).Trim()
            : location.StartsWith(StationPrefix, StringComparison.Ordinal) ? "" : location.Trim();
        string label = room.Length > 0 ? name + " · " + room : name;
        if (station.name != name)
        {
            Undo.RecordObject(station.gameObject, "Nummerer arbeidsstasjon");
            station.name = name;
        }
        if (location != label)
        {
            Undo.RecordObject(station, "Nummerer stasjonens lokasjon");
            station.Configure(station.Point, label, station.transform.InverseTransformPoint(station.Anchor));
        }
        TextMeshPro sign = station.GetComponentInChildren<TextMeshPro>(true);
        if (sign != null && sign.text != name)
        {
            Undo.RecordObject(sign, "Nummerer skilt");
            sign.text = name;
        }
    }
}
