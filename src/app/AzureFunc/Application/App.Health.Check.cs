using GarageGroup.Infra;
using PrimeFuncPack;

namespace GarageGroup.Internal.ProductionCalendar;

partial class Application
{
    [HttpFunction("HealthCheck", HttpMethodName.Get, Route = "health", AuthLevel = HttpAuthorizationLevel.Function)]
    internal static Dependency<IHealthCheckHandler> UseHealthCheck()
        =>
        HealthCheck.UseServices(
            UseStorageApi().UseServiceHealthCheckApi("StorageApi"))
        .UseHealthCheckHandler();
}
