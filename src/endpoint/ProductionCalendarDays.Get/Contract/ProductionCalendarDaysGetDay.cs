using System;

namespace GarageGroup.Internal.ProductionCalendar;

public sealed record class ProductionCalendarDaysGetDay
{
    public DateOnly Date { get; init; }

    public DayType DayType { get; init; }

    public string? Comment { get; init; }

    public bool IsWorkingDay => DayType.IsWorkingDay();
}
