using System;
using System.Collections.Generic;

public enum WorkShift { Day, Night }
public enum EquipmentPoint { Computer, Printer, Workstation, Network, SetupDesk, Monitor, Server, Storage }
public enum JobPhase { Available, Accepted, Investigating, Working, Completed, Ready }
public enum JobPage { Equipment, Account, Programs, Updates, Performance, Network, Security }

public sealed class JobTarget
{
    public EquipmentPoint Point { get; }
    public string Location { get; }
    public string Id { get; }

    public JobTarget(EquipmentPoint point, string location, string id = null)
    {
        Point = point;
        Location = location;
        Id = id ?? point + ":" + location;
    }

    public static string DisplayLocation(EquipmentPoint point, string location)
    {
        if (string.IsNullOrWhiteSpace(location)) return "Utstyr";
        int divider = location.IndexOf(" · ", StringComparison.Ordinal);
        if (divider < 0) return location;
        string room = location.Substring(divider + 3).Trim();
        switch (point)
        {
            case EquipmentPoint.Printer:
            case EquipmentPoint.Server:
                return room.Length > 0 ? char.ToUpperInvariant(room[0]) + room.Substring(1) : location;
            case EquipmentPoint.Storage: return "Lager";
            default: return location.Substring(0, divider);
        }
    }
}

public sealed class JobStep
{
    public string Action { get; }
    public Supply Item { get; }
    public float Seconds { get; }
    public bool Physical { get; }
    public bool DigitalProcess { get; }

    public JobStep(string action, float seconds = 0f, Supply item = Supply.None, bool physical = false, bool digitalProcess = false)
    {
        Action = action;
        Seconds = seconds;
        Item = item;
        Physical = physical;
        DigitalProcess = digitalProcess;
    }
}

public sealed class JobFault
{
    public string Check { get; }
    public string Clue { get; }
    public int Reward { get; }
    public IReadOnlyList<JobStep> Steps { get; }
    public string Inspection { get; }
    public JobPage Page { get; }
    public EquipmentPoint? TargetOverride { get; }
    public string Id { get; }

    public JobFault(string check, string clue, int reward, params JobStep[] steps)
        : this(check, "Undersøk " + check.ToLowerInvariant(), clue, reward, JobPage.Equipment, null, steps)
    {
    }

    public JobFault(string check, string inspection, string clue, int reward, JobPage page,
        EquipmentPoint? targetOverride, params JobStep[] steps)
        : this(check, check, inspection, clue, reward, page, targetOverride, steps)
    {
    }

    public JobFault(string id, string check, string inspection, string clue, int reward, JobPage page,
        EquipmentPoint? targetOverride, params JobStep[] steps)
    {
        Check = check;
        Id = id;
        Inspection = inspection;
        Clue = clue;
        Reward = reward;
        Page = page;
        TargetOverride = targetOverride;
        Steps = Array.AsReadOnly(steps);
    }

    public static string PageName(JobPage page)
    {
        switch (page)
        {
            case JobPage.Account: return "Konto";
            case JobPage.Programs: return "Programmer";
            case JobPage.Updates: return "Oppdatering";
            case JobPage.Performance: return "Ytelse";
            case JobPage.Network: return "Nettverk";
            case JobPage.Security: return "Sikkerhet";
            default: return "Utstyr";
        }
    }
}

public sealed class JobDefinition
{
    public string Id { get; }
    public string Title { get; }
    public string Description { get; }
    public WorkShift Shift { get; }
    public EquipmentPoint Target { get; }
    public bool Network { get; }
    public int Weight { get; }
    public IReadOnlyList<JobFault> Faults { get; }
    public IReadOnlyList<string> Checks { get; }

    public JobDefinition(string id, string title, string description, WorkShift shift, EquipmentPoint target,
        bool network, int weight, JobFault[] faults, params string[] checks)
    {
        Id = id;
        Title = title;
        Description = description;
        Shift = shift;
        Target = target;
        Network = network;
        Weight = weight;
        Faults = Array.AsReadOnly(faults);
        Checks = Array.AsReadOnly(checks);
    }
}

public sealed class ShiftJob
{
    public int Number { get; }
    public JobDefinition Definition { get; }
    public JobFault Fault { get; }
    public JobTarget Target { get; }
    public JobPhase Phase { get; internal set; }
    public bool Diagnosed { get; internal set; }
    public string Observation { get; internal set; } = "";
    public int StepIndex { get; internal set; }
    public JobStep CurrentStep => StepIndex < Fault.Steps.Count ? Fault.Steps[StepIndex] : null;
    public int Reward => Fault.Reward;

    internal ShiftJob(int number, JobDefinition definition, JobFault fault, JobTarget target)
    {
        Number = number;
        Definition = definition;
        Fault = fault;
        Target = target;
        Phase = JobPhase.Available;
    }
}
