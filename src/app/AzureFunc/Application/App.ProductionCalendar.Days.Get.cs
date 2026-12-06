using PrimeFuncPack;

namespace GarageGroup.Internal.ProductionCalendar;

partial class Application
{
    internal static Dependency<IProductionCalendarDaysGetHandler> UseProductionCalendarDaysGetHandler()
        =>
        UseStorageApi().UseProductionCalendarDaysGetHandler();
}
