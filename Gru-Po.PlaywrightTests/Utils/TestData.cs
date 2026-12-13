using System.Collections.Generic;
using NUnit.Framework;

namespace GruPo.PlaywrightTests.Utils;

public static class TestData
{
    public static string UniqueEmail(string prefix) =>
        $"{prefix}.{Guid.NewGuid():N}"[..24] + "@clinic-test.local";

    /// <summary>
    /// Returns a future weekday date offset by at least <paramref name="workdaysAhead"/> workdays,
    /// formatted for an HTML datetime-local input (yyyy-MM-ddTHH:mm).
    /// </summary>
    public static DateTime FutureWorkday(int workdaysAhead)
    {
        var day = DateTime.Today;
        var added = 0;
        while (added < workdaysAhead)
        {
            day = day.AddDays(1);
            if (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                added++;
        }
        return day;
    }

    /// <summary>
    /// Returns the next upcoming Saturday or Sunday in the future.
    /// </summary>
    public static DateTime NextWeekend()
    {
        var day = DateTime.Today.AddDays(1);
        while (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            day = day.AddDays(1);
        return day;
    }

    public static DateTime NextDayOfWeek(DayOfWeek target)
    {
        var day = DateTime.Today.AddDays(1);
        while (day.DayOfWeek != target)
            day = day.AddDays(1);
        return day;
    }

    public static string ToDateTimeLocal(DateTime dt) => dt.ToString("yyyy-MM-ddTHH:mm");

    public static string ToDateInput(DateTime dt) => dt.ToString("yyyy-MM-dd");
}
