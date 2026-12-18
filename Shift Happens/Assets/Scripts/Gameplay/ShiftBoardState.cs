using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public sealed class ShiftJobSave
{
    public int Number;
    public string Definition;
    public string Fault;
    public string Target;
    public JobPhase Phase;
    public int Step;
    public bool Diagnosed;
    public string Observation;
}

[Serializable]
public sealed class ShiftBoardSave
{
    public int ShiftId;
    public WorkShift Shift;
    public int NextNumber;
    public float Remaining;
    public float Duration;
    public string[] Recent;
    public ShiftJobSave[] Available;
    public ShiftJobSave[] Active;
    public ShiftJobSave[] History;
}

public sealed partial class ShiftBoard
{
    public ShiftBoardSave Capture() => new ShiftBoardSave
    {
        ShiftId = shiftId, Shift = Shift, NextNumber = nextNumber, Remaining = remaining, Duration = totalDuration,
        Recent = recent.ToArray(), Available = available.Select(CaptureJob).ToArray(),
        Active = Active == null ? Array.Empty<ShiftJobSave>() : new[] { CaptureJob(Active) },
        History = history.Select(CaptureJob).ToArray()
    };

    private static ShiftJobSave CaptureJob(ShiftJob job) => new ShiftJobSave
    {
        Number = job.Number, Definition = job.Definition.Id, Fault = job.Fault.Id, Target = job.Target.Id,
        Phase = job.Phase, Step = job.StepIndex, Diagnosed = job.Diagnosed, Observation = job.Observation
    };

    public bool Restore(ShiftBoardSave state, IReadOnlyList<JobDefinition> savedDefinitions = null)
    {
        if (state == null || state.Available == null || state.Active == null || state.Active.Length > 1
            || state.History == null || state.Recent == null || state.Recent.Length > 4 || state.NextNumber < 1
            || state.ShiftId < 0 || !Enum.IsDefined(typeof(WorkShift), state.Shift)
            || !ValidSeconds(state.Remaining) || !ValidSeconds(state.Duration) || state.Remaining > state.Duration) return false;
        savedDefinitions ??= definitions;
        if (state.Recent.Any(id => savedDefinitions.All(definition => definition.Id != id))) return false;

        var seen = new HashSet<int>();
        ShiftJob[] queue = ReadJobs(state.Available, seen, state.NextNumber, savedDefinitions);
        ShiftJob[] active = ReadJobs(state.Active, seen, state.NextNumber, savedDefinitions);
        ShiftJob[] complete = ReadJobs(state.History, seen, state.NextNumber, savedDefinitions);
        if (queue == null || active == null || complete == null || queue.Any(job => job.Phase != JobPhase.Available
            || job.StepIndex != 0 || job.Diagnosed) || complete.Any(job => job.Phase != JobPhase.Completed
            || !job.Diagnosed || job.CurrentStep != null)) return false;
        ShiftJob current = active.SingleOrDefault();
        bool working = current?.Phase == JobPhase.Working;
        if (working != (state.Remaining > 0f) || current != null && (current.Phase == JobPhase.Available
            || current.Phase == JobPhase.Completed || current.CurrentStep == null || !current.Diagnosed && current.StepIndex != 0
            || working && (!current.Diagnosed || state.Duration > current.CurrentStep.Seconds))) return false;

        shiftId = state.ShiftId;
        Shift = state.Shift;
        nextNumber = state.NextNumber;
        remaining = state.Remaining;
        totalDuration = state.Duration;
        available.Clear();
        // Bare tilbud som kan trekkes i den nye katalogen, blir med videre i køen.
        available.AddRange(queue.Where(job => definitions.Contains(job.Definition)));
        history.Clear();
        history.AddRange(complete);
        recent.Clear();
        foreach (string id in state.Recent.Where(id => definitions.Any(definition => definition.Id == id))) recent.Enqueue(id);
        Active = current;
        if (available.Count < queue.Length) Refill();
        return true;
    }

    private static bool ValidSeconds(float value) => value >= 0f && !float.IsInfinity(value);

    private ShiftJob[] ReadJobs(ShiftJobSave[] rows, HashSet<int> seen, int next, IReadOnlyList<JobDefinition> savedDefinitions)
    {
        var result = new ShiftJob[rows.Length];
        for (int i = 0; i < rows.Length; i++)
        {
            ShiftJobSave row = rows[i];
            if (row == null || row.Number < 1 || row.Number >= next || !seen.Add(row.Number)
                || !Enum.IsDefined(typeof(JobPhase), row.Phase)) return null;
            JobDefinition def = definitions.FirstOrDefault(candidate => candidate.Id == row.Definition
                && candidate.Faults.Any(fault => fault.Id == row.Fault))
                ?? savedDefinitions.FirstOrDefault(candidate => candidate.Id == row.Definition);
            JobFault fault = def?.Faults.FirstOrDefault(candidate => candidate.Id == row.Fault);
            if (fault == null || row.Step < 0 || row.Step > fault.Steps.Count
                || !targets.TryGetValue(fault.TargetOverride ?? def.Target, out JobTarget[] choices)) return null;
            int match = Array.FindIndex(choices, candidate => candidate.Id == row.Target);
            if (match < 0 || match != Array.FindLastIndex(choices, candidate => candidate.Id == row.Target)) return null;
            JobTarget target = choices[match];
            result[i] = new ShiftJob(row.Number, def, fault, target)
            {
                Phase = row.Phase, StepIndex = row.Step, Diagnosed = row.Diagnosed, Observation = row.Observation ?? ""
            };
        }
        return result;
    }
}
