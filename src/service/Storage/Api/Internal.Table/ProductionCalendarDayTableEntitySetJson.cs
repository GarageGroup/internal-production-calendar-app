using System;
using System.Text.Json.Serialization;

namespace GarageGroup.Internal.ProductionCalendar;

internal sealed record class ProductionCalendarDayTableEntitySetJson
{
    [JsonPropertyName("value")]
    public FlatArray<ProductionCalendarDayTableEntity> Value { get; init; }
}
