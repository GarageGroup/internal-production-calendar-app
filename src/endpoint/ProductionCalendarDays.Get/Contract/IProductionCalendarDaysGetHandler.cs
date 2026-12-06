using System;
using System.Threading;
using System.Threading.Tasks;

namespace GarageGroup.Internal.ProductionCalendar;

public interface IProductionCalendarDaysGetHandler
{
    ValueTask<Result<ProductionCalendarDaysGetOut, Failure<ProductionCalendarDaysGetFailureCode>>> HandleAsync(
        ProductionCalendarDaysGetIn input, CancellationToken cancellationToken);
}
