using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed partial class ShiftSession : MonoBehaviour
{
    public enum Screen { Main, MainSettings, Play, Computer, Equipment, Pause, PauseSettings, Workstation, Phone, ConfirmNew }

    [SerializeField] private FirstPersonCamera view;
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private ShiftTarget[] targets;
    [SerializeField, Min(0)] private int startingBalance = 300;
    [SerializeField, Min(1)] private int offerLimit = 3;
    [SerializeField, Range(0, 23)] private int dayStartsAt = 6;
    [SerializeField, Range(1, 24)] private int nightStartsAt = 18;
    [SerializeField, Range(0f, 0.9f)] private float toolBonus = 0.25f;
    [SerializeField, Min(0.5f)] private float reach = 2.6f;
    [SerializeField] private bool fixedSeed;
    [SerializeField] private int seed = 42;

    private const string SensitivityKey = "ShiftHappens.MouseSensitivity";
    private const string ThemeKey = "ShiftHappens.Desktop.DarkMode";
    private Movement movement;
    private ShiftTarget focused;
    private ShiftTarget openedTarget;
    private ShiftInterface ui;
    private Dictionary<ShiftTarget, JobTarget> jobTargets;
    private ShiftWorkstationGuide workstationGuide;
    private ShiftJob guidedJob;
    private ShiftTarget guidedStation;
    private string notice = "";
    private float noticeEnds;
    private bool previousMove;
    private bool previousLook;
    private bool blocked;
    private Supply lastOrder;
    private float lastOrderTime;

    public ShiftBoard Board { get; private set; }
    public ShiftEquipment Equipment { get; private set; }
    public Screen Current { get; private set; }
    public ShiftTarget OpenedTarget => openedTarget;
    public ShiftJob OpenedJob { get; private set; }
    public JobPage? WorkstationPage { get; private set; }
    public bool DarkDesktop { get; private set; }
    public float Sensitivity => view.mouseSensitivity;
    public int Minute => cycle.MinuteOfDay;
    public string Notice => Time.unscaledTime < noticeEnds ? notice : "";
    public int SelectedSlot { get; private set; }

    private void Start()
    {
        movement = GetComponent<Movement>();
        if (view == null || cycle == null || movement == null || targets == null)
        {
            Debug.LogError("ShiftSession mangler spiller, klokke eller utstyrskoblinger.", this);
            enabled = false;
            return;
        }

        view.mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, view.mouseSensitivity), 0.25f, 6f);
        DarkDesktop = PlayerPrefs.GetInt(ThemeKey, 0) == 1;
        // Bare utstyr som er aktivt ved starten av økten kan få en ticket.
        jobTargets = targets.Where(target => target != null && target.isActiveAndEnabled).Distinct()
            .ToDictionary(target => target, target => new JobTarget(target.Point,
                JobTarget.DisplayLocation(target.Point, target.Location), target.SaveId));
        StartProgress();
        workstationGuide = new ShiftWorkstationGuide(transform, jobTargets.Keys);
        ui = new ShiftInterface(this);
        SetScreen(Screen.Main);
        ObserveClock();
    }

    private void Update()
    {
        if (ui == null) return;
        if (Current == Screen.Play || Current == Screen.Computer || Current == Screen.Equipment
            || Current == Screen.Workstation || Current == Screen.Phone)
        {
            ObserveClock();
            Board.Advance(Time.deltaTime);
            AdvanceOfficeScan(Time.deltaTime);
        }
        RefreshWorkstation();

        // Ett sted håndterer Escape og E. Samme trykk får aldri to virkninger.
        if (Input.GetKeyDown(KeyCode.Escape)) Escape();
        else if (Input.GetKeyDown(KeyCode.T) && (Current == Screen.Play || Current == Screen.Phone)) TogglePhone();
        else if (Current == Screen.Play)
        {
            focused = FindTarget();
            if (focused != null && Input.GetKeyDown(KeyCode.E)) UseTarget(focused);
            else SelectQuickSlot();
        }

        string prompt = Current != Screen.Play ? "" : focused != null ? Prompt(focused) : NearbyStation();
        ui.Tick(prompt);
        UpdateProgress();
    }

    public void Quit()
    {
        if (savingEnabled && !SaveGame()) return;
        savingEnabled = false;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void SetSensitivity(float value)
    {
        view.mouseSensitivity = Mathf.Clamp(value, 0.25f, 6f);
        PlayerPrefs.SetFloat(SensitivityKey, view.mouseSensitivity);
        PlayerPrefs.Save();
    }

    public void SetTheme(bool dark)
    {
        DarkDesktop = dark;
        PlayerPrefs.SetInt(ThemeKey, dark ? 1 : 0);
        PlayerPrefs.Save();
        ui.RefreshTheme();
    }

    public void SetScreen(Screen next)
    {
        if (next != Screen.Workstation && RemoteConnected) RemoteConnected = false;
        Current = next;
        bool playable = next == Screen.Play;
        if (blocked != !playable)
        {
            if (!playable)
            {
                previousMove = movement.canMove;
                previousLook = view.canLook;
            }
            movement.SetCanMove(playable && previousMove);
            view.SetCanLook(playable && previousLook);
            blocked = !playable;
        }

        Cursor.lockState = playable ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !playable;
        Time.timeScale = next == Screen.Main || next == Screen.MainSettings
            || next == Screen.Pause || next == Screen.PauseSettings || next == Screen.ConfirmNew ? 0f : 1f;
        ui.Show(next);
    }

    public void AcceptJob(int number)
    {
        if (Current != Screen.Computer && Current != Screen.Phone) return;
        if (Current == Screen.Phone && !Board.Available.Any(job => job.Number == number && job.Definition.Shift == WorkShift.Day)) return;
        if (Board.TryAccept(number)) Notify("Oppgaven er akseptert.");
        else Notify("Oppgaven kan ikke tas nå. Sjekk aktiv oppgave og lager.");
    }

    public void Buy(Supply item)
    {
        if (Current != Screen.Computer) return;
        // Et dobbeltklikk på samme vare skal bare legge inn én bestilling.
        if (lastOrder == item && Time.unscaledTime - lastOrderTime < 0.35f) return;
        if (Equipment.TryBuy(item, out string response, Progress.Level))
        {
            lastOrder = item;
            lastOrderTime = Time.unscaledTime;
            Board.TrySecurityDiagnosis();
        }
        Notify(response);
    }

    public void Take(Supply item)
    {
        if (Current != Screen.Equipment || openedTarget == null || openedTarget.Point != EquipmentPoint.Storage) return;
        if (Equipment.TryTake(item)) Notify("Du hentet " + ShiftEquipment.Find(item).Name.ToLowerInvariant() + ".");
    }

    public void Store(Supply item)
    {
        if (Current != Screen.Equipment || openedTarget == null || openedTarget.Point != EquipmentPoint.Storage) return;
        if (Equipment.TryStoreStack(item)) Notify("Utstyret ble lagt tilbake på lageret.");
    }

    public void Inspect(string check)
    {
        if (Current != Screen.Equipment || openedTarget == null) return;
        Board.Inspect(GetJobTarget(openedTarget), check);
    }

    public void OpenWorkstationPage(JobPage? page)
    {
        if (Current != Screen.Workstation || openedTarget == null || page == JobPage.Equipment) return;
        WorkstationPage = page;
        if (page.HasValue) Board.OpenWorkstationPage(GetJobTarget(openedTarget), page.Value);
        ui.Invalidate();
    }

    public void Repair(int jobNumber, int stepIndex, string action)
    {
        JobPage? page = Current == Screen.Workstation ? WorkstationPage
            : Current == Screen.Equipment ? JobPage.Equipment : (JobPage?)null;
        if (!page.HasValue || openedTarget == null || Board.Active?.Number != jobNumber
            || Board.Active.StepIndex != stepIndex) return;
        Board.ChooseAction(GetJobTarget(openedTarget), action, page.Value, RemoteConnected);
    }

    public JobTarget GetJobTarget(ShiftTarget target)
        => target != null && jobTargets.TryGetValue(target, out JobTarget jobTarget) ? jobTarget : null;

    private void RefreshWorkstation()
    {
        ShiftJob active = Board.Active;
        if (guidedJob != active)
        {
            guidedJob = active;
            guidedStation = active?.Target.Point == EquipmentPoint.Workstation
                ? jobTargets.First(pair => pair.Value == active.Target).Key : null;
        }
        workstationGuide.Show(guidedStation != null && guidedStation.isActiveAndEnabled ? guidedStation : null);
    }

    private string NearbyStation()
    {
        if (guidedStation == null || !guidedStation.isActiveAndEnabled) return "";
        Vector3 offset = guidedStation.Anchor - view.playerCamera.position;
        return offset.sqrMagnitude <= reach * reach && HasTargetSight(guidedStation, offset.normalized, offset.magnitude)
            ? GetJobTarget(guidedStation).Location : "";
    }

    private void ObserveClock()
    {
        int start = Mathf.Clamp(dayStartsAt, 0, 23);
        int end = Mathf.Clamp(nightStartsAt, start + 1, 24);
        bool report = Progress.ObserveDay(cycle.DayNumber - (cycle.MinuteOfDay < start * 60 ? 1 : 0));
        Board.ObserveClock(cycle.DayNumber, cycle.MinuteOfDay, start * 60, end * 60);
        if (report)
        {
            ProgressChanged();
            Notify("Arbeidsrapport tilgjengelig");
        }
    }

    private void Escape()
    {
        switch (Current)
        {
            case Screen.Workstation when RemoteConnected: SetScreen(Screen.Computer); break;
            case Screen.Computer:
            case Screen.Equipment:
            case Screen.Workstation:
            case Screen.Phone:
            case Screen.Pause: SetScreen(Screen.Play); break;
            case Screen.Play: SetScreen(Screen.Pause); break;
            case Screen.ConfirmNew:
            case Screen.MainSettings: SetScreen(Screen.Main); break;
            case Screen.PauseSettings: SetScreen(Screen.Pause); break;
        }
    }

    private ShiftTarget FindTarget()
    {
        Transform camera = view.playerCamera;
        ShiftTarget best = null;
        float score = float.PositiveInfinity;
        foreach (ShiftTarget target in targets)
        {
            if (target == null || !target.isActiveAndEnabled || !CanUse(target)) continue;
            Vector3 offset = target.Anchor - camera.position;
            float distance = offset.magnitude;
            if (distance <= 0.01f || distance > reach) continue;
            Vector3 direction = offset / distance;
            float alignment = Vector3.Dot(direction, camera.forward);
            if (alignment < 0.48f) continue;
            float candidate = distance + 2f * (1f - alignment);
            if (candidate >= score) continue;

            if (!HasTargetSight(target, direction, distance)) continue;
            best = target;
            score = candidate;
        }
        return best;
    }

    private bool HasTargetSight(ShiftTarget target, Vector3 direction, float distance)
    {
        // Eget utstyr og bordplaten er gyldige treff, mens vegger fortsatt sperrer.
        if (!Physics.Raycast(view.playerCamera.position, direction, out RaycastHit hit, distance - 0.15f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return true;
        Renderer desk = workstationGuide.GetDesk(target);
        return hit.transform.IsChildOf(target.transform) || hit.transform.IsChildOf(transform)
            || (desk != null && hit.transform == desk.transform);
    }

    private bool CanUse(ShiftTarget target) => target.Point == EquipmentPoint.Computer
        || target.Point == EquipmentPoint.Storage || Board.AtActiveTarget(GetJobTarget(target));

    private string Prompt(ShiftTarget target)
    {
        if (target.Point == EquipmentPoint.Computer) return "E  –  Bruk PC-en";
        if (target.Point == EquipmentPoint.Storage) return "E  –  Åpne utstyrslager";
        JobTarget jobTarget = GetJobTarget(target);
        string verb = Board.Active.Fault.Page == JobPage.Equipment ? "Undersøk " : "Bruk PC · ";
        return "E  –  " + verb + jobTarget.Location;
    }

    private void SelectQuickSlot()
    {
        for (int slot = 0; slot < ShiftEquipment.SlotCount; slot++)
        {
            if (!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + slot))) continue;
            SetQuickSlot(slot);
            return;
        }

        float wheel = Input.mouseScrollDelta.y;
        if (wheel != 0f)
            SetQuickSlot((SelectedSlot + (wheel < 0f ? 1 : ShiftEquipment.SlotCount - 1)) % ShiftEquipment.SlotCount);
    }

    private void SetQuickSlot(int slot)
    {
        SelectedSlot = slot;
        ui.RefreshToolbar();
    }

    private void UseTarget(ShiftTarget target)
    {
        if (target == null || !target.isActiveAndEnabled || !CanUse(target)) return;
        openedTarget = target;
        OpenedJob = Board.AtActiveTarget(GetJobTarget(target)) ? Board.Active : null;
        WorkstationPage = null;
        Screen screen = target.Point == EquipmentPoint.Computer ? Screen.Computer
            : OpenedJob != null && OpenedJob.Fault.Page != JobPage.Equipment ? Screen.Workstation : Screen.Equipment;
        SetScreen(screen);
    }

    private void Notify(string message)
    {
        notice = message;
        noticeEnds = Time.unscaledTime + 4.5f;
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        workstationGuide?.Dispose();
        office?.Dispose();
        if (ui != null) ui.Dispose();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void SetTestTime(float hour)
    {
        if (Board == null) return;
        BeginTestProfile();
        cycle.SetTestTime(Mathf.Repeat(hour, 24f));
        ObserveClock();
    }

    public bool TestOffer(string id, int faultIndex)
    {
        BeginTestProfile();
        return Board != null && Board.OfferForTesting(ShiftJobCatalog.All.FirstOrDefault(job => job.Id == id), faultIndex);
    }

    public void TestCredit(int amount = 500) { BeginTestProfile(); Equipment?.Credit(amount); }
    public void TestSupply(Supply item) { BeginTestProfile(); Equipment?.AddTestSupply(item); }
    public void TestResetBoard() { BeginTestProfile(); Board?.ResetForTesting(); }
    public void TestOpenComputer()
    {
        if (Current != Screen.Play) return;
        ShiftTarget computer = Array.Find(targets, target => target != null && target.Point == EquipmentPoint.Computer);
        if (computer != null) UseTarget(computer);
    }
#endif
}
