using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class ShiftBoard
{
    private readonly IReadOnlyList<JobDefinition> definitions;
    private readonly Dictionary<EquipmentPoint, JobTarget[]> targets;
    private readonly ShiftEquipment equipment;
    private readonly Random random;
    private readonly int limit;
    private readonly float toolBonus;
    private readonly List<ShiftJob> available = new List<ShiftJob>();
    private readonly List<ShiftJob> history = new List<ShiftJob>();
    private readonly Queue<string> recent = new Queue<string>();
    private int shiftId = int.MinValue;
    private int nextNumber = 1;
    private float remaining;
    private float totalDuration;

    public IReadOnlyList<ShiftJob> Available => available;
    public IReadOnlyList<ShiftJob> History => history;
    public ShiftJob Active { get; private set; }
    public WorkShift Shift { get; private set; }
    public float Remaining => remaining;
    public bool Busy => remaining > 0f;
    public float ActionProgress => Busy ? 1f - remaining / totalDuration : 0f;
    public Supply MissingPart
    {
        get
        {
            Supply item = Active?.CurrentStep?.Item ?? Supply.None;
            return Active?.Diagnosed == true && !Busy && item != Supply.None && equipment.Carried(item) == 0 ? item : Supply.None;
        }
    }
    public event Action Changed;
    public event Action<ShiftJob> Completed;
    public event Action<WorkShift, int> NewOffers;

    public ShiftBoard(IReadOnlyList<JobDefinition> definitions, IEnumerable<JobTarget> targets,
        ShiftEquipment equipment, int seed, int queueLimit, float toolBonus)
    {
        this.definitions = definitions;
        this.targets = targets.GroupBy(target => target.Point).ToDictionary(group => group.Key, group => group.ToArray());
        this.equipment = equipment;
        random = new Random(seed);
        limit = Math.Max(1, queueLimit);
        this.toolBonus = Math.Max(0f, Math.Min(0.9f, toolBonus));
    }

    public void ObserveClock(int dayNumber, int minute, int dayStart, int nightStart)
    {
        bool night = minute < dayStart || minute >= nightStart;
        int calendarDay = minute < dayStart ? dayNumber - 1 : dayNumber;
        int id = calendarDay * 2 + (night ? 1 : 0);
        if (id == shiftId) return;

        // Nattskiftet beholder samme ID når datoen veksler ved midnatt.
        shiftId = id;
        Shift = night ? WorkShift.Night : WorkShift.Day;
        available.Clear();
        Refill();
        Changed?.Invoke();
    }

    public bool TryAccept(int number)
    {
        if (Active != null) return false;
        ShiftJob job = available.Find(candidate => candidate.Number == number);
        if (job == null || !CanSupply(job.Fault)) return false;
        available.Remove(job);
        Active = job;
        job.Phase = JobPhase.Accepted;
        Remember(job.Definition.Id);
        if (!TrySecurityDiagnosis()) Changed?.Invoke();
        return true;
    }

    public bool TrySecurityDiagnosis()
    {
        if (!equipment.Owns(Supply.SecuritySoftware) || Active?.Definition.Shift != WorkShift.Night
            || Active.Fault.Page != JobPage.Security || Active.Diagnosed || Busy) return false;
        RecordInspection(Active, true);
        return true;
    }

    public bool CanConnectRemotely(JobTarget target)
    {
        if (!equipment.Owns(Supply.RemoteSoftware) || !StationOnline(target)) return false;
        if (!AtActiveTarget(target)) return true;
        return Active.Fault.Page != JobPage.Equipment
            && (Active.Fault.Page != JobPage.Security || equipment.Owns(Supply.SecuritySoftware));
    }

    public bool StationOnline(JobTarget target) => target != null && target.Point == EquipmentPoint.Workstation
        && (!AtActiveTarget(target) || Active.Fault.Page != JobPage.Equipment);

    public string Inspect(JobTarget target, string check)
    {
        if (!AtActiveTarget(target) || Busy || Active.Fault.Page != JobPage.Equipment
            || !Active.Definition.Checks.Contains(check)) return "Dette kan ikke undersøkes nå.";
        ShiftJob job = Active;
        return RecordInspection(job, check == job.Fault.Check);
    }

    public bool OpenWorkstationPage(JobTarget target, JobPage page)
    {
        if (!AtActiveTarget(target) || target.Point != EquipmentPoint.Workstation || page == JobPage.Equipment
            || Active.Fault.Page != page) return false;
        if (!Active.Diagnosed) RecordInspection(Active, true);
        return true;
    }

    private string RecordInspection(ShiftJob job, bool found)
    {
        if (found) job.Diagnosed = true;
        job.Phase = job.Diagnosed ? JobPhase.Ready : JobPhase.Investigating;
        job.Observation = found ? job.Fault.Clue : "Ingen feil funnet her.";
        Changed?.Invoke();
        return job.Observation;
    }

    public string NetworkHint(JobTarget target)
    {
        if (!AtActiveTarget(target) || !Active.Definition.Network || equipment.Carried(Supply.NetworkTester) == 0)
            return "";
        return "Nettverkstester · " + Active.Fault.Clue;
    }

    public string ChooseAction(JobTarget target, string action, JobPage page = JobPage.Equipment, bool remote = false)
    {
        if (!AtActiveTarget(target) || Busy || Active.Fault.Page != page) return "Handlingen er ikke tilgjengelig her.";
        if (remote && !CanConnectRemotely(target)) return "PC-en kan ikke fjernstyres.";
        if (!Active.Diagnosed) return "Sjekk hva som er galt først.";
        JobStep step = Active.CurrentStep;
        if (action != step.Action) return "Sjekk funnet og prøv igjen.";
        if (step.Item != Supply.None && equipment.Carried(step.Item) == 0)
            return "Du må hente " + ShiftEquipment.Find(step.Item).Name.ToLowerInvariant() + " på lageret.";

        Active.Phase = JobPhase.Working;
        float bonus = 0f;
        if (step.Physical)
        {
            if (equipment.Carried(Supply.ToolKit) > 0) bonus = toolBonus;
            if (equipment.Carried(Supply.AdvancedKit) > 0) bonus = Math.Max(bonus, ShiftEquipment.AdvancedToolBonus);
        }
        if (remote && step.DigitalProcess && equipment.Owns(Supply.BetterComputer)) bonus = ShiftEquipment.ComputerBonus;
        totalDuration = step.Seconds * (1f - bonus);
        remaining = totalDuration;
        if (Busy)
        {
            Changed?.Invoke();
            return "Arbeid pågår …";
        }

        FinishStep();
        return Active == null ? "Oppgaven er fullført." : "Steget er ferdig.";
    }

    public void Advance(float seconds)
    {
        if (!Busy || seconds <= 0f) return;
        remaining = Math.Max(0f, remaining - seconds);
        if (!Busy) FinishStep();
    }

    public bool AtActiveTarget(JobTarget target) => Active != null && Active.Target == target;

    public string NextObjective(JobPage? openPage = null)
    {
        ShiftJob job = Active;
        if (job == null) return "";
        JobStep step = job.CurrentStep;
        if (Busy) return "Pågår · " + step.Action;
        Supply missing = MissingPart;
        if (missing != Supply.None) return "Hent " + ShiftEquipment.Find(missing).Name.ToLowerInvariant() + " på lageret";
        if (openPage == null && !job.Diagnosed) return "Gå til " + job.Target.Location;
        if (openPage != null && openPage != job.Fault.Page) return "Åpne " + JobFault.PageName(job.Fault.Page);
        return job.Diagnosed ? step.Action : job.Fault.Inspection;
    }

    private void FinishStep()
    {
        ShiftJob job = Active;
        JobStep step = job.CurrentStep;
        // Forbruk skjer først når den godkjente reparasjonen faktisk er ferdig.
        if (!equipment.TryConsume(step.Item))
        {
            job.Phase = JobPhase.Ready;
            Changed?.Invoke();
            return;
        }
        job.StepIndex++;
        if (job.CurrentStep == null)
        {
            job.Phase = JobPhase.Completed;
            history.Add(job);
            Active = null;
            equipment.Credit(job.Reward);
            Refill();
            Completed?.Invoke(job);
        }
        else job.Phase = JobPhase.Ready;
        Changed?.Invoke();
    }

    private void Refill()
    {
        int count = 0;
        while (available.Count < limit)
        {
            // Reserver en plass til en oppgave som kan løses uten å kjøpe deler.
            bool needsFree = (available.Count == 0 || available.Count == limit - 1) && !available.Any(job => IsFree(job.Fault));
            if (!TryGenerate(needsFree) && (!needsFree || !TryGenerate(false))) break;
            count++;
        }
        if (count > 0) NewOffers?.Invoke(Shift, count);
    }

    private bool TryGenerate(bool freeOnly)
    {
        var candidates = definitions
            .Where(def => def.Shift == Shift && def.Weight > 0
                && Active?.Definition.Id != def.Id && available.All(job => job.Definition.Id != def.Id))
            .Select(def => (Definition: def, Faults: def.Faults.Where(fault => HasTarget(def, fault)
                && CanSupply(fault) && (!freeOnly || IsFree(fault))).ToArray()))
            .Where(candidate => candidate.Faults.Length > 0).ToList();
        if (candidates.Count == 0) return false;

        // Velg kandidater som ikke nylig ble brukt, dersom slike kandidater finnes.
        var fresh = candidates.Where(candidate => !recent.Contains(candidate.Definition.Id)).ToList();
        if (fresh.Count > 0) candidates = fresh;
        else
        {
            string oldest = recent.First(id => candidates.Any(candidate => candidate.Definition.Id == id));
            candidates = candidates.Where(candidate => candidate.Definition.Id == oldest).ToList();
        }
        int roll = random.Next(candidates.Sum(candidate => candidate.Definition.Weight));
        foreach (var candidate in candidates)
        {
            roll -= candidate.Definition.Weight;
            if (roll >= 0) continue;
            JobFault fault = candidate.Faults[random.Next(candidate.Faults.Length)];
            available.Add(CreateJob(candidate.Definition, fault));
            return true;
        }
        return false;
    }

    private bool CanSupply(JobFault fault) => fault.Steps
        .Where(step => step.Item != Supply.None).GroupBy(step => step.Item)
        .All(group => (long)equipment.AtStorage(group.Key) + equipment.Carried(group.Key) >= group.Count());

    private static bool IsFree(JobFault fault) => fault.Steps.All(step => step.Item == Supply.None);

    private bool HasTarget(JobDefinition definition, JobFault fault)
        => targets.ContainsKey(fault.TargetOverride ?? definition.Target);

    private ShiftJob CreateJob(JobDefinition definition, JobFault fault)
    {
        // En ticket låses til én stasjon fra den opprettes til den blir fullført.
        JobTarget[] choices = targets[fault.TargetOverride ?? definition.Target];
        JobTarget target = choices.Length == 1 ? choices[0] : choices[random.Next(choices.Length)];
        return new ShiftJob(nextNumber++, definition, fault, target);
    }

    private void Remember(string id)
    {
        recent.Enqueue(id);
        if (recent.Count > 4) recent.Dequeue();
    }

    internal bool OfferForTesting(JobDefinition definition, int faultIndex)
    {
        if (definition == null || !definitions.Contains(definition) || faultIndex < 0 || faultIndex >= definition.Faults.Count
            || !HasTarget(definition, definition.Faults[faultIndex]))
            return false;
        available.RemoveAll(job => job.Definition.Id == definition.Id);
        if (available.Count >= limit) available.RemoveAt(available.Count - 1);
        available.Insert(0, CreateJob(definition, definition.Faults[faultIndex]));
        Changed?.Invoke();
        return true;
    }

    internal void ResetForTesting()
    {
        Active = null;
        remaining = 0f;
        recent.Clear();
        available.Clear();
        history.Clear();
        Refill();
        Changed?.Invoke();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    internal void ClearTestHistory() => history.Clear();
#endif
}
