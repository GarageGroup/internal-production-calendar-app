using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace GarageGroup.Internal.ProductionCalendar;

partial class Function
{
    [Function("GetProductionCalendarDays")]
    public static async Task<HttpResponseData> GetProductionCalendarDaysAsync(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "production-calendar/{country}/{dateFrom}/{dateTo}")] HttpRequestData request,
        string country, string dateFrom, string dateTo, CancellationToken cancellationToken)
    {
        if (TryParseDate(dateFrom, out var calendarDateFrom) is false || TryParseDate(dateTo, out var calendarDateTo) is false)
        {
            return await WriteErrorAsync(request, HttpStatusCode.BadRequest, "Dates must have yyyy-MM-dd format.", cancellationToken)
                .ConfigureAwait(false);
        }

        var handler = Application.UseProductionCalendarDaysGetHandler().Resolve(request.FunctionContext.InstanceServices);
        var input = new ProductionCalendarDaysGetIn
        {
            Country = country,
            DateFrom = calendarDateFrom,
            DateTo = calendarDateTo
        };

        var result = await handler.HandleAsync(input, cancellationToken).ConfigureAwait(false);
        if (result.IsSuccess)
        {
            var calendar = result.SuccessOrThrow();
            return await WriteJsonAsync(request, HttpStatusCode.OK, new ProductionCalendarDaysJson
            {
                Country = calendar.Country,
                DateFrom = calendar.DateFrom,
                DateTo = calendar.DateTo,
                Days = calendar.Days.Map(MapDayJson)
            }, cancellationToken).ConfigureAwait(false);

            ProductionCalendarDayJson MapDayJson(ProductionCalendarDaysGetDay day)
                =>
                new()
                {
                    Date = day.Date,
                    Country = calendar.Country,
                    IsWorkingDay = day.IsWorkingDay,
                    DayType = day.DayType,
                    Comment = day.Comment
                };
        }

        var failure = result.FailureOrThrow();
        var isInvalid = failure.FailureCode is ProductionCalendarDaysGetFailureCode.Invalid;

        return await WriteErrorAsync(
            request,
            isInvalid ? HttpStatusCode.BadRequest : HttpStatusCode.InternalServerError,
            isInvalid ? failure.FailureMessage : "Failed to get production calendar days.",
            cancellationToken).ConfigureAwait(false);
    }
}
