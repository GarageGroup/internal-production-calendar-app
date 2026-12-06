namespace GarageGroup.Internal.ProductionCalendar;

internal sealed partial class ProductionCalendarDaysGetHandler : IProductionCalendarDaysGetHandler
{
    // The longest period is a leap year
    private const int MaxDaysCount = 366;

    private readonly IProductionCalendarDaysStorageGetSupplier storageApi;

    internal ProductionCalendarDaysGetHandler(IProductionCalendarDaysStorageGetSupplier storageApi)
        =>
        this.storageApi = storageApi;
}
