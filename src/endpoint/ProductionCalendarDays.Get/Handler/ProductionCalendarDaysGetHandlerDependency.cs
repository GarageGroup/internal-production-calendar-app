using System;
using PrimeFuncPack;

namespace GarageGroup.Internal.ProductionCalendar;

public static class ProductionCalendarDaysGetHandlerDependency
{
    public static Dependency<IProductionCalendarDaysGetHandler> UseProductionCalendarDaysGetHandler<TStorageApi>(
        this Dependency<TStorageApi> dependency)
        where TStorageApi : IProductionCalendarDaysStorageGetSupplier
    {
        ArgumentNullException.ThrowIfNull(dependency);
        return dependency.Map<IProductionCalendarDaysGetHandler>(CreateHandler);

        static ProductionCalendarDaysGetHandler CreateHandler(TStorageApi storageApi)
        {
            ArgumentNullException.ThrowIfNull(storageApi);
            return new(storageApi);
        }
    }
}
