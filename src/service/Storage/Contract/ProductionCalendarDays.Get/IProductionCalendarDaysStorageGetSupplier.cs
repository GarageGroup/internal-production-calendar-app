using System;
using System.Threading;
using System.Threading.Tasks;

namespace GarageGroup.Internal.ProductionCalendar;

public interface IProductionCalendarDaysStorageGetSupplier
{
    ValueTask<Result<ProductionCalendarDaysStorageGetOut, Failure<StorageFailureCode>>> GetDaysAsync(
        ProductionCalendarDaysStorageGetIn input, CancellationToken cancellationToken);
}
