using System;

namespace GarageGroup.Internal.ProductionCalendar;

public readonly record struct ProductionCalendarDaysStorageGetOut
{
    public required FlatArray<ProductionCalendarDaysStorageGetItem> Days { get; init; }
}
