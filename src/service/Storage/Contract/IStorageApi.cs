using GarageGroup.Infra;

namespace GarageGroup.Internal.ProductionCalendar;

public interface IStorageApi :
    IProductionCalendarDayStorageGetSupplier,
    IProductionCalendarDaysStorageGetSupplier,
    IProductionCalendarDayStorageSetSupplier,
    IPingSupplier;
