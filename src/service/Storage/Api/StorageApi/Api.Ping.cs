using System;
using System.Threading;
using System.Threading.Tasks;
using GarageGroup.Infra;

namespace GarageGroup.Internal.ProductionCalendar;

partial class StorageApi
{
    // The health check reads at most one key of the table: it proves that the table exists and the application may read it
    public ValueTask<Result<Unit, Failure<Unit>>> PingAsync(
        Unit input, CancellationToken cancellationToken)
        =>
        AsyncPipeline.Pipe(
            input, cancellationToken)
        .Pipe(
            BuildPingHttpSendIn)
        .PipeValue(
            httpApi.SendAsync)
        .Map(
            Unit.From,
            static failure => failure.ToStandardFailure("An unexpected HTTP failure occurred when pinging the production calendar table:")
                .WithFailureCode<Unit>(default));

    private HttpSendIn BuildPingHttpSendIn(Unit _)
        =>
        new(HttpVerb.Get, $"{option.TableName}()?$top=1&$select=PartitionKey")
        {
            Headers = BuildHeaders()
        };
}
