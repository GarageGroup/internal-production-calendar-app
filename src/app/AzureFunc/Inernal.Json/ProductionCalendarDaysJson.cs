using System;

namespace GarageGroup.Internal.ProductionCalendar;

internal sealed record class ProductionCalendarDaysJson
{
    public required string Country { get; init; }

    public required DateOnly DateFrom { get; init; }

    public required DateOnly DateTo { get; init; }

    public required FlatArray<ProductionCalendarDayJson> Days { get; init; }
}
