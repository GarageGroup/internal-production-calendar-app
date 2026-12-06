using System;

namespace GarageGroup.Internal.ProductionCalendar;

public readonly record struct ProductionCalendarDaysGetIn
{
    public required string Country { get; init; }

    public DateOnly DateFrom { get; init; }

    public DateOnly DateTo { get; init; }
}
