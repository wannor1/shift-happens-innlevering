using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public sealed partial class ShiftSession
{
    private const float SaveInterval = 20f;
    public const float OfficeScanSeconds = 5f;
    private ShiftSaveFiles saveFiles;
    private LoadedGame savedGame;
    private bool primaryValid;
    private bool savingEnabled;
    private bool savePending;
    private float nextSave;
    private bool testProfile;
    private double startingHour;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private Quaternion spawnLook;
    private ShiftOfficeLayout office;
    private float scanRemaining;

    private sealed class LoadedGame
    {
        public ShiftSave Data;
        public ShiftEquipment Equipment;
        public ShiftBoard Board;
        public ShiftProgress Progress;
    }

    public ShiftProgress Progress { get; private set; }
    public bool CanContinue => savedGame != null;
    public string SaveMessage { get; private set; } = "";
    public bool RemoteConnected { get; private set; }
    public bool ScanRunning => scanRemaining > 0f;
    public string ScanResult { get; private set; } = "";
    public IReadOnlyList<ShiftTarget> Stations => jobTargets.Keys.Where(target => target.Point == EquipmentPoint.Workstation)
        .OrderBy(target => int.TryParse(target.SaveId.Replace("workstation-", ""), out int index) ? index : int.MaxValue).ToArray();

    private ShiftBoard CreateBoard(ShiftEquipment equipment) => new ShiftBoard(ShiftJobCatalog.All, jobTargets.Values,
        equipment, fixedSeed ? seed : Environment.TickCount, offerLimit, toolBonus);

    private void StartProgress()
    {
        startingHour = cycle.Hour;
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        spawnLook = view.playerCamera.localRotation;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        testProfile = Environment.GetCommandLineArgs().Contains("-shift-test-profile");
#endif
        SetSaveFiles();
        ReadSave();
        BindNewGame();
        office = new ShiftOfficeLayout(this, jobTargets.Keys);
    }

    private void SetSaveFiles()
    {
        string name = testProfile ? "shift-happens-test.json" : "shift-happens.json";
        string directory = Application.persistentDataPath;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (testProfile)
        {
            string[] args = Environment.GetCommandLineArgs();
            int option = Array.IndexOf(args, "-shift-save-dir");
            if (option >= 0 && option + 1 < args.Length && Path.IsPathRooted(args[option + 1])) directory = args[option + 1];
        }
#endif
        saveFiles = new ShiftSaveFiles(Path.Combine(directory, name));
    }

    private void ReadSave()
    {
        savedGame = saveFiles.Read(DecodeSave, out primaryValid);
        SaveMessage = savedGame != null && !primaryValid ? "Fortsett fra sikkerhetskopi."
            : savedGame == null && saveFiles.Exists ? "Kunne ikke lese lagringen." : "";
    }

    private LoadedGame DecodeSave(string json)
    {
        ShiftSave data = JsonUtility.FromJson<ShiftSave>(json);
        if (data == null || !data.HasValidHeader) return null;
        ShiftEquipment equipment = ShiftEquipment.Restore(data.Equipment);
        if (equipment == null) return null;
        ShiftBoard board = CreateBoard(equipment);
        if (!board.Restore(data.Board, ShiftJobCatalog.SavedDefinitions)) return null;
        ShiftProgress progress = ShiftProgress.Restore(data.Progress, board.History);
        if (progress == null || progress.Today.Day > data.Day) return null;
        return new LoadedGame { Data = data, Equipment = equipment, Board = board, Progress = progress };
    }

    private void BindNewGame()
    {
        var equipment = new ShiftEquipment(startingBalance);
        BindGame(equipment, CreateBoard(equipment), new ShiftProgress());
    }

    private void BindGame(ShiftEquipment equipment, ShiftBoard board, ShiftProgress progress)
    {
        if (Board != null)
        {
            Board.Changed -= ProgressChanged;
            Board.Completed -= CompleteJob;
            Board.NewOffers -= NotifyOffers;
            Equipment.Changed -= ProgressChanged;
            Equipment.Purchased -= Progress.Spend;
        }
        Equipment = equipment;
        Board = board;
        Progress = progress;
        Board.Changed += ProgressChanged;
        Board.Completed += CompleteJob;
        Board.NewOffers += NotifyOffers;
        Equipment.Changed += ProgressChanged;
        Equipment.Purchased += Progress.Spend;
    }

    private void ProgressChanged()
    {
        ui?.Invalidate();
        office?.Refresh(Equipment);
        if (savingEnabled) savePending = true;
    }

    private void CompleteJob(ShiftJob job)
    {
        bool promoted = Progress.Complete(job);
        Notify(promoted ? "Nytt nivå · " + Progress.Title : "Oppgave fullført · +" + job.Reward + " kr");
    }

    private void NotifyOffers(WorkShift shift, int count)
        => Notify((shift == WorkShift.Day ? "Nye tickets · " : "Nye sikkerhetsvarsler · ") + count);

    public void NewGame()
    {
        if (saveFiles.Exists) SetScreen(Screen.ConfirmNew);
        else ConfirmNewGame();
    }

    public void ConfirmNewGame()
    {
        if (Current != Screen.ConfirmNew && (Current != Screen.Main || saveFiles.Exists)) return;
        BindNewGame();
        EnterGame(1, startingHour, 0);
        SaveGame();
    }

    public void ContinueGame()
    {
        if (Current != Screen.Main) return;
        ReadSave();
        if (savedGame == null) { SetScreen(Screen.Main); return; }
        LoadGame(savedGame);
    }

    private void LoadGame(LoadedGame game)
    {
        BindGame(game.Equipment, game.Board, game.Progress);
        EnterGame(game.Data.Day, game.Data.Hour, game.Data.SelectedSlot);
    }

    private void EnterGame(int day, double hour, int slot)
    {
        // Tid, utstyr og oppgaver er lastet før spilleren kan bruke kontoret.
        cycle.RestoreTime(day, hour);
        CharacterController controller = GetComponent<CharacterController>();
        controller.enabled = false;
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        controller.enabled = true;
        movement.ResetVelocity();
        view.RestoreLook(spawnLook);
        openedTarget = focused = null;
        OpenedJob = null;
        WorkstationPage = null;
        lastOrder = Supply.None;
        scanRemaining = 0f;
        ScanResult = "";
        noticeEnds = 0f;
        SelectedSlot = slot;
        ui.ResetWindows();
        office.Refresh(Equipment);
        savingEnabled = true;
        savePending = false;
        nextSave = Time.unscaledTime + SaveInterval;
        SetScreen(Screen.Play);
        ObserveClock();
    }

    public void ReturnToMain()
    {
        if (savingEnabled && !SaveGame()) return;
        savingEnabled = false;
        ReadSave();
        SetScreen(Screen.Main);
    }

    private void UpdateProgress()
    {
        // Hendelser merker økten. Skriving skjer etter at kjøp, forbruk og belønning er ferdige.
        if (savingEnabled && (savePending || Time.unscaledTime >= nextSave && Time.timeScale > 0f)) SaveGame();
    }

    private bool SaveGame()
    {
        if (!savingEnabled) return false;
        savePending = false;
        nextSave = Time.unscaledTime + SaveInterval;
        var data = new ShiftSave
        {
            Version = ShiftSave.CurrentVersion, Day = cycle.DayNumber, Hour = cycle.Hour, SelectedSlot = SelectedSlot,
            Board = Board.Capture(), Equipment = Equipment.Capture(), Progress = Progress.Capture()
        };
        try
        {
            saveFiles.Write(JsonUtility.ToJson(data), primaryValid);
            primaryValid = true;
            return true;
        }
        catch (IOException error) { Debug.LogWarning(error.Message, this); }
        catch (UnauthorizedAccessException error) { Debug.LogWarning(error.Message, this); }
        SaveMessage = "Kunne ikke lagre spillet.";
        Notify(SaveMessage);
        if (Current == Screen.Pause || Current == Screen.Main) SetScreen(Current);
        return false;
    }

    private void OnApplicationQuit() => SaveGame();

    public void TogglePhone()
    {
        if (Current == Screen.Phone) SetScreen(Screen.Play);
        else if (Current == Screen.Play && Equipment.Owns(Supply.Phone)) SetScreen(Screen.Phone);
    }

    public bool CanRemote(ShiftTarget station) => station != null && station.isActiveAndEnabled && Board.CanConnectRemotely(GetJobTarget(station));

    public void ConnectRemote(ShiftTarget station)
    {
        if (Current != Screen.Computer || !CanRemote(station)) return;
        openedTarget = station;
        OpenedJob = Board.AtActiveTarget(GetJobTarget(station)) ? Board.Active : null;
        WorkstationPage = null;
        RemoteConnected = true;
        SetScreen(Screen.Workstation);
    }

    public void LeaveComputer() => SetScreen(RemoteConnected ? Screen.Computer : Screen.Play);
    public string StationName => GetJobTarget(openedTarget)?.Location ?? "";
    public string[] CameraNames => office.CameraNames;
    public RenderTexture ViewCamera(int index) => Current == Screen.Computer && Equipment.Owns(Supply.Monitoring) ? office.View(index) : null;
    public void StopCamera() => office?.Stop();

    public void StartOfficeScan()
    {
        if (Current != Screen.Computer || ScanRunning) return;
        scanRemaining = OfficeScanSeconds * (Equipment.Owns(Supply.BetterComputer) ? 1f - ShiftEquipment.ComputerBonus : 1f);
        ScanResult = "";
        ui.Invalidate();
    }

    private void AdvanceOfficeScan(float seconds)
    {
        if (!ScanRunning) return;
        scanRemaining = Mathf.Max(0f, scanRemaining - seconds);
        if (ScanRunning) return;
        var stations = Stations;
        int online = stations.Count(station => station.isActiveAndEnabled && Board.StationOnline(GetJobTarget(station)));
        int alerts = Board.Available.Count(job => job.Definition.Shift == WorkShift.Night);
        ScanResult = $"{online}/{stations.Count} stasjoner svarer · {alerts} nye sikkerhetsvarsler";
        ui.Invalidate();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void BeginTestProfile()
    {
        if (testProfile || Equipment == null) return;
        testProfile = true;
        SetSaveFiles();
        ReadSave();
        Notify("Testprofil aktiv");
    }

    public bool TestProfile => testProfile;
    public void TestSetLevel(int level) => TestSetCompleted(ShiftProgress.Required(level));
    public void TestSetCompleted(int total)
    {
        BeginTestProfile();
        Board.ClearTestHistory();
        Progress.SetTestTotal(total);
        ProgressChanged();
    }
    public void TestUpgrade(Supply item) { BeginTestProfile(); Equipment.GrantTestUpgrade(item); }
    public void TestReport()
    {
        BeginTestProfile();
        cycle.RestoreTime(cycle.DayNumber + 1, Mathf.Clamp(dayStartsAt, 0, 23));
        ObserveClock();
    }
    public bool TestSave() { BeginTestProfile(); savingEnabled = true; return SaveGame(); }
    public bool TestLoad()
    {
        BeginTestProfile();
        ReadSave();
        if (savedGame == null) return false;
        LoadGame(savedGame);
        return true;
    }
#endif
}
