using System;

namespace GarageGroup.Internal.ProductionCalendar;

public sealed record class ProductionCalendarDaysGetOut
{
    public required string Country { get; init; }

    public DateOnly DateFrom { get; init; }

    public DateOnly DateTo { get; init; }

    public required FlatArray<ProductionCalendarDaysGetDay> Days { get; init; }
}
