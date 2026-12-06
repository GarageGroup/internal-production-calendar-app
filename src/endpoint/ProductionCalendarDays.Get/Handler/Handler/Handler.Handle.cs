using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace GarageGroup.Internal.ProductionCalendar;

partial class ProductionCalendarDaysGetHandler
{
    public ValueTask<Result<ProductionCalendarDaysGetOut, Failure<ProductionCalendarDaysGetFailureCode>>> HandleAsync(
        ProductionCalendarDaysGetIn input, CancellationToken cancellationToken)
        =>
        AsyncPipeline.Pipe(
            input, cancellationToken)
        .Pipe(
            BuildStorageGetIn)
        .ForwardValue(
            GetDaysAsync);

    private ValueTask<Result<ProductionCalendarDaysGetOut, Failure<ProductionCalendarDaysGetFailureCode>>> GetDaysAsync(
        ProductionCalendarDaysStorageGetIn input, CancellationToken cancellationToken)
        =>
        AsyncPipeline.Pipe(
            input, cancellationToken)
        .PipeValue(
            storageApi.GetDaysAsync)
        .Map(
            storageOut => new ProductionCalendarDaysGetOut
            {
                Country = input.Country,
                DateFrom = input.DateFrom,
                DateTo = input.DateTo,
                Days = storageOut.Days.Map(MapDay)
            },
            static failure => failure.MapFailureCode(MapFailureCode));

    private static Result<ProductionCalendarDaysStorageGetIn, Failure<ProductionCalendarDaysGetFailureCode>> BuildStorageGetIn(
        ProductionCalendarDaysGetIn input)
    {
        var country = input.Country.OrEmpty().Trim().ToUpperInvariant();
        if (country.Length is not 2
            || char.IsAsciiLetter(country[0]) is false
            || char.IsAsciiLetter(country[1]) is false)
        {
            return Failure.Create(ProductionCalendarDaysGetFailureCode.Invalid, "Country must contain two ASCII letters.");
        }

        if (input.DateFrom > input.DateTo)
        {
            return Failure.Create(
                ProductionCalendarDaysGetFailureCode.Invalid, "The first date of the period must not be later than the last one.");
        }

        if (input.DateTo.DayNumber - input.DateFrom.DayNumber >= MaxDaysCount)
        {
            return Failure.Create(
                ProductionCalendarDaysGetFailureCode.Invalid,
                $"The period must not exceed {MaxDaysCount.ToString(CultureInfo.InvariantCulture)} days.");
        }

        return new ProductionCalendarDaysStorageGetIn
        {
            Country = country,
            DateFrom = input.DateFrom,
            DateTo = input.DateTo
        };
    }

    private static ProductionCalendarDaysGetDay MapDay(ProductionCalendarDaysStorageGetItem day)
        =>
        new()
        {
            Date = day.Date,
            DayType = day.DayType,
            Comment = day.Comment
        };

    private static ProductionCalendarDaysGetFailureCode MapFailureCode(StorageFailureCode failureCode)
        =>
        failureCode switch
        {
            StorageFailureCode.Invalid => ProductionCalendarDaysGetFailureCode.Invalid,
            _ => ProductionCalendarDaysGetFailureCode.Unknown
        };
}
