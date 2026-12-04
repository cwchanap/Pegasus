using System;

namespace Pegasus.Core;

/// <summary>
/// The slot clock. Each day has two slots (afternoon, evening); every activity spends
/// one. Bed is open once it is evening. Sleeping starts the night; waking starts the
/// next day's afternoon. There is no deadline: the slice ends when the coffee shop
/// is escaped, and the calendar keeps counting until then. A new game starts on the
/// prologue, the night before Day 1 (day 0, at night).
/// </summary>
public static class Clock
{
    /// <summary>The prologue's day: its night is the one before Day 1.</summary>
    public const int PrologueDay = 0;

    public static bool IsPrologue(GameState s) => s.Day == PrologueDay;

    /// <summary>Day 1, the first mission's day (and Night 1 after it).</summary>
    public static bool IsFirstDay(GameState s) => s.Day == PrologueDay + 1;

    public static bool CanSpendSlot(GameState s) => s.Slot is TimeSlot.Afternoon or TimeSlot.Evening;

    public static bool CanSleep(GameState s) => s.Slot is TimeSlot.Evening or TimeSlot.Late;

    public static void SpendSlot(GameState s)
    {
        if (!CanSpendSlot(s)) throw new InvalidOperationException($"No slot left on day {s.Day} ({s.Slot})");
        s.Mutate(() => s.Slot = s.Slot == TimeSlot.Afternoon ? TimeSlot.Evening : TimeSlot.Late);
    }

    public static void Sleep(GameState s)
    {
        if (!CanSleep(s)) throw new InvalidOperationException($"Too early to sleep ({s.Slot})");
        s.Mutate(() => s.Slot = TimeSlot.Night);
    }

    public static void Wake(GameState s)
    {
        if (s.Slot != TimeSlot.Night) throw new InvalidOperationException($"Not night ({s.Slot})");
        s.Mutate(() => { s.Day++; s.Slot = TimeSlot.Afternoon; });
    }

    /// <summary>Day 1 is Monday 13 July; the slice is a summer week.</summary>
    public static DateTime Date(int day) => new DateTime(2026, 7, 13).AddDays(day - 1);

    /// <summary>The calendar date now. The night's 3 AM falls on the morning after the day it follows.</summary>
    public static DateTime Date(GameState s) => Date(s.Slot == TimeSlot.Night ? s.Day + 1 : s.Day);

    public static string Describe(GameState s) => s.Slot switch
    {
        TimeSlot.Night => IsPrologue(s) ? L10n.Tr("The night before Day 1") : L10n.Tr("Night {0}", s.Day),
        TimeSlot.Late => L10n.Tr("Day {0} · Late evening", s.Day),
        TimeSlot.Evening => L10n.Tr("Day {0} · Evening", s.Day),
        _ => L10n.Tr("Day {0} · Afternoon", s.Day),
    };

    // Names by DayOfWeek (Sunday first) and by month; each language words a date its own way.
    private static readonly string[] Weekdays =
        { L10n.Key("Sunday"), L10n.Key("Monday"), L10n.Key("Tuesday"), L10n.Key("Wednesday"), L10n.Key("Thursday"), L10n.Key("Friday"), L10n.Key("Saturday") };
    private static readonly string[] ShortWeekdays =
        { L10n.Key("SUN"), L10n.Key("MON"), L10n.Key("TUE"), L10n.Key("WED"), L10n.Key("THU"), L10n.Key("FRI"), L10n.Key("SAT") };
    private static readonly string[] Months =
    {
        L10n.Key("January"), L10n.Key("February"), L10n.Key("March"), L10n.Key("April"), L10n.Key("May"), L10n.Key("June"),
        L10n.Key("July"), L10n.Key("August"), L10n.Key("September"), L10n.Key("October"), L10n.Key("November"), L10n.Key("December"),
    };

    /// <summary>The HUD's date block: "7/14" over "TUE".</summary>
    public static (string Date, string Weekday) Short(DateTime date) =>
        (L10n.Tr("{0}/{1}", date.Month, date.Day), L10n.Tr(ShortWeekdays[(int)date.DayOfWeek]));

    /// <summary>"Tuesday, July 14".</summary>
    public static string Long(DateTime date) =>
        L10n.Tr("{0}, {1} {2}", L10n.Tr(Weekdays[(int)date.DayOfWeek]), L10n.Tr(Months[date.Month - 1]), date.Day);
}
