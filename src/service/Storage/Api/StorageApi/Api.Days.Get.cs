using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GarageGroup.Infra;

namespace GarageGroup.Internal.ProductionCalendar;

partial class StorageApi
{
    public ValueTask<Result<ProductionCalendarDaysStorageGetOut, Failure<StorageFailureCode>>> GetDaysAsync(
        ProductionCalendarDaysStorageGetIn input, CancellationToken cancellationToken)
        =>
        AsyncPipeline.Pipe(
            input, cancellationToken)
        .Pipe(
            ValidateDaysGetIn)
        .ForwardValue(
            InnerGetDaysAsync);

    private static Result<ProductionCalendarDaysStorageGetIn, Failure<StorageFailureCode>> ValidateDaysGetIn(
        ProductionCalendarDaysStorageGetIn input)
    {
        var country = NormalizeCountry(input.Country);
        if (IsInvalidCountry(country))
        {
            return Failure.Create(StorageFailureCode.Invalid, "Country must contain two ASCII letters.");
        }

        if (input.DateFrom > input.DateTo)
        {
            return Failure.Create(StorageFailureCode.Invalid, "The first date of the period must not be later than the last one.");
        }

        return input with
        {
            Country = country
        };
    }

    // A year is one partition, so the period is read with one range query per year
    private async ValueTask<Result<ProductionCalendarDaysStorageGetOut, Failure<StorageFailureCode>>> InnerGetDaysAsync(
        ProductionCalendarDaysStorageGetIn input, CancellationToken cancellationToken)
    {
        var days = new List<ProductionCalendarDaysStorageGetItem>();

        for (var year = input.DateFrom.Year; year <= input.DateTo.Year; year++)
        {
            var dateFrom = year == input.DateFrom.Year ? input.DateFrom : new DateOnly(year, 1, 1);
            var dateTo = year == input.DateTo.Year ? input.DateTo : new DateOnly(year, 12, 31);

            var result = await GetPartitionDaysAsync(input.Country, dateFrom, dateTo, days, cancellationToken).ConfigureAwait(false);
            if (result.IsFailure)
            {
                return result.FailureOrThrow();
            }
        }

        return new ProductionCalendarDaysStorageGetOut
        {
            Days = days.ToFlatArray()
        };
    }

    private async ValueTask<Result<Unit, Failure<StorageFailureCode>>> GetPartitionDaysAsync(
        string country, DateOnly dateFrom, DateOnly dateTo, List<ProductionCalendarDaysStorageGetItem> days, CancellationToken cancellationToken)
    {
        var partitionKey = BuildPartitionKey(country, dateFrom);
        string? nextPartitionKey = null;
        string? nextRowKey = null;

        // Table Storage may return a part of the range with continuation headers
        for (var page = 0; page < MaxDaysPageCount; page++)
        {
            var request = new HttpSendIn(HttpVerb.Get, BuildDaysQueryUrl(partitionKey, dateFrom, dateTo, nextPartitionKey, nextRowKey))
            {
                Headers = BuildHeaders()
            };

            var response = await httpApi.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.IsFailure)
            {
                return response.FailureOrThrow()
                    .ToStandardFailure("An unexpected HTTP failure occurred when getting production calendar days:")
                    .WithFailureCode(StorageFailureCode.Unknown);
            }

            var success = response.SuccessOrThrow();

            var failure = AddDaysOrFailure(success, country, partitionKey, dateFrom, dateTo, days);
            if (failure is not null)
            {
                return failure.Value;
            }

            nextPartitionKey = GetHeaderValue(success.Headers, NextPartitionKeyHeaderName);
            nextRowKey = GetHeaderValue(success.Headers, NextRowKeyHeaderName);

            if (string.IsNullOrEmpty(nextPartitionKey))
            {
                return Result.Success<Unit>(default);
            }
        }

        return Failure.Create(StorageFailureCode.Unknown, "Production calendar days response contains too many pages.");
    }

    private static Failure<StorageFailureCode>? AddDaysOrFailure(
        HttpSendOut response,
        string country,
        string partitionKey,
        DateOnly dateFrom,
        DateOnly dateTo,
        List<ProductionCalendarDaysStorageGetItem> days)
    {
        try
        {
            var entitySet = response.Body.DeserializeFromJson<ProductionCalendarDayTableEntitySetJson>();
            if (entitySet is null)
            {
                return Failure.Create(StorageFailureCode.Unknown, "Production calendar days response is empty.");
            }

            foreach (var entity in entitySet.Value)
            {
                if (entity is null
                    || string.Equals(entity.PartitionKey, partitionKey, StringComparison.Ordinal) is false
                    || DateOnly.TryParseExact(entity.Date, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) is false
                    || string.Equals(entity.RowKey, BuildRowKey(date), StringComparison.Ordinal) is false
                    || date < dateFrom
                    || date > dateTo)
                {
                    return Failure.Create(StorageFailureCode.Unknown, "Production calendar days response contains invalid keys or date.");
                }

                var dayType = MapDayType(entity.DayType);
                if (dayType is null)
                {
                    return Failure.Create(StorageFailureCode.Unknown, "Production calendar days response contains an invalid day type.");
                }

                days.Add(
                    new()
                    {
                        Country = country,
                        Date = date,
                        DayType = dayType.Value,
                        Comment = entity.Comment
                    });
            }

            return null;
        }
        catch (JsonException exception)
        {
            return Failure.Create(StorageFailureCode.Unknown, "Production calendar days response is invalid.", exception);
        }
    }

    private string BuildDaysQueryUrl(string partitionKey, DateOnly dateFrom, DateOnly dateTo, string? nextPartitionKey, string? nextRowKey)
    {
        var filter = $"PartitionKey eq '{partitionKey}' and RowKey ge '{BuildRowKey(dateFrom)}' and RowKey le '{BuildRowKey(dateTo)}'";
        var url = $"{option.TableName}()?$filter={Uri.EscapeDataString(filter)}&$select=PartitionKey,RowKey,Date,DayType,Comment";

        if (string.IsNullOrEmpty(nextPartitionKey) is false)
        {
            url += $"&NextPartitionKey={Uri.EscapeDataString(nextPartitionKey)}";
        }

        if (string.IsNullOrEmpty(nextRowKey) is false)
        {
            url += $"&NextRowKey={Uri.EscapeDataString(nextRowKey)}";
        }

        return url;
    }

    private static string? GetHeaderValue(FlatArray<KeyValuePair<string, string>> headers, string name)
    {
        foreach (var header in headers)
        {
            if (string.Equals(header.Key, name, StringComparison.OrdinalIgnoreCase))
            {
                return header.Value;
            }
        }

        return null;
    }
}
