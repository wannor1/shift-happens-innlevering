using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public sealed class ShiftReport
{
    public int Day;
    public int Tickets;
    public int Security;
    public long Income;
    public long Expenses;
    public List<int> Promotions = new List<int>();
    public long Profit => Income - Expenses;

    public bool IsValid => Day >= 0 && Tickets >= 0 && Security >= 0 && Income >= 0 && Expenses >= 0
        && Promotions != null && Promotions.All(level => level >= 2 && level <= ShiftProgress.LevelCount)
        && Promotions.Count == Promotions.Distinct().Count();
}

[Serializable]
public sealed class ShiftProgressSave
{
    public int Tickets;
    public int Security;
    public long Income;
    public long Expenses;
    public ShiftReport Today;
    public ShiftReport[] Reports;
}

public sealed class ShiftProgress
{
    private static readonly int[] Thresholds = { 0, 10, 25, 50, 100 };
    private static readonly string[] Titles = { "IT-assistent", "IT-tekniker", "Driftstekniker", "Systemadministrator", "IT-ansvarlig" };
    private readonly List<ShiftReport> reports = new List<ShiftReport>();
    private readonly HashSet<int> recorded = new HashSet<int>();

    public static int LevelCount => Thresholds.Length;
    public static int Required(int level) => Thresholds[level - 1];
    public int Tickets { get; private set; }
    public int Security { get; private set; }
    public long Income { get; private set; }
    public long Expenses { get; private set; }
    public int Total => Tickets + Security;
    public int Level => Array.FindLastIndex(Thresholds, threshold => Total >= threshold) + 1;
    public string Title => Titles[Level - 1];
    public ShiftReport Today { get; private set; }
    public IReadOnlyList<ShiftReport> Reports => reports;

    public bool ObserveDay(int day)
    {
        if (Today == null) { Today = new ShiftReport { Day = day }; return false; }
        if (day <= Today.Day) return false;
        reports.Add(Today);
        Today = new ShiftReport { Day = day };
        return true;
    }

    public bool Complete(ShiftJob job)
    {
        if (job.Phase != JobPhase.Completed || !recorded.Add(job.Number)) return false;
        int before = Level;
        if (job.Definition.Shift == WorkShift.Night) { Security++; Today.Security++; }
        else { Tickets++; Today.Tickets++; }
        Income += job.Reward;
        Today.Income += job.Reward;
        if (Level == before) return false;
        Today.Promotions.Add(Level);
        return true;
    }

    public void Spend(int amount)
    {
        Expenses += amount;
        Today.Expenses += amount;
    }

    public ShiftProgressSave Capture() => new ShiftProgressSave
    {
        Tickets = Tickets, Security = Security, Income = Income, Expenses = Expenses,
        Today = Today, Reports = reports.ToArray()
    };

    public static ShiftProgress Restore(ShiftProgressSave state, IEnumerable<ShiftJob> history)
    {
        if (state?.Today == null || !state.Today.IsValid || state.Reports == null
            || state.Tickets < 0 || state.Security < 0 || (long)state.Tickets + state.Security > int.MaxValue
            || state.Income < 0 || state.Expenses < 0) return null;
        int previous = -1;
        foreach (ShiftReport report in state.Reports)
        {
            if (report == null || !report.IsValid || report.Day <= previous || report.Day >= state.Today.Day) return null;
            previous = report.Day;
        }
        var completed = history.ToArray();
        if (completed.Count(job => job.Definition.Shift == WorkShift.Day) > state.Tickets
            || completed.Count(job => job.Definition.Shift == WorkShift.Night) > state.Security) return null;
        var progress = new ShiftProgress
        {
            Tickets = state.Tickets, Security = state.Security, Income = state.Income, Expenses = state.Expenses, Today = state.Today
        };
        progress.reports.AddRange(state.Reports);
        progress.recorded.UnionWith(completed.Select(job => job.Number));
        return progress;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void SetTestTotal(int total)
    {
        Tickets = Math.Max(0, Math.Min(total, 10000));
        Security = 0;
        recorded.Clear();
        Today?.Promotions.Clear();
    }
#endif
}
