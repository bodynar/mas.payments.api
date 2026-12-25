namespace MAS.Payments.Infrastructure.Middleware
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Threading.Tasks;

    using MAS.Payments.Infrastructure.Exceptions;

    using Microsoft.AspNetCore.Http;

    using Newtonsoft.Json;
    using Serilog;

    public class ExceptionHandlerMiddleware(
        RequestDelegate next
    )
    {
        public async Task Invoke(HttpContext httpContext)
        {
            httpContext.Request.EnableBuffering();

            try
            {
                await next(httpContext).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                await HandleExceptionAsync(httpContext, e).ConfigureAwait(false);
            }
        }

        private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var (statusCode, message) = DescribeException(exception);

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)statusCode;

            var endpoint = context.GetEndpoint();
            var actionName = endpoint?.Metadata?.GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>();

            var controllerFile = actionName != null
                ? $"{actionName.ControllerTypeInfo.Name}.cs"
                : "Unknown";

            var methodName = actionName?.ActionName ?? "Unknown";

            var queryParams = context.Request.QueryString.HasValue
                ? context.Request.QueryString.Value
                : null;

            string body = null;
            if (context.Request.Body != null && context.Request.ContentLength > 0)
            {
                context.Request.Body.Position = 0;
                using var reader = new StreamReader(context.Request.Body, leaveOpen: true);
                body = await reader.ReadToEndAsync().ConfigureAwait(false);
            }

            var requestParams = new { query = queryParams, body };
            var requestParamsJson = JsonConvert.SerializeObject(requestParams, Formatting.None);

            if (statusCode == HttpStatusCode.InternalServerError)
            {
                Log.Error(
                    "File: {ControllerFile}, Method: {MethodName}, Params: {RequestParams}\n{StackTrace}\n{ErrorMessage}",
                    controllerFile, methodName, requestParamsJson, exception.StackTrace, exception.Message);
            }
            else
            {
                Log.Warning(
                    "File: {ControllerFile}, Method: {MethodName}, Params: {RequestParams}\n{ErrorMessage}",
                    controllerFile, methodName, requestParamsJson, message);
            }

            var serializedException = JsonConvert.SerializeObject(new
            {
                Success = false,
                Message = message,
            });

            await context.Response.WriteAsync(serializedException).ConfigureAwait(false);
        }

        // A request the API cannot accept is answered with its reason under a 4xx code;
        // any other failure stays an opaque 500, because its details are for the log only
        private static (HttpStatusCode StatusCode, string Message) DescribeException(Exception exception)
        {
            // The command and query processors wrap what a handler threw, so the reason sits in the wrapped one
            var cause = exception is CommandExecutionException or QueryExecutionException && exception.InnerException != null
                ? exception.InnerException
                : exception;

            if (cause is EntityNotFoundException)
            {
                return (HttpStatusCode.NotFound, cause.Message);
            }

            // Either a value the rules refuse, or a rule of the handler that received the request
            if (RequestFault.Is(cause) || cause is CommandExecutionException or QueryExecutionException)
            {
                return (HttpStatusCode.BadRequest, cause.Message);
            }

            return (HttpStatusCode.InternalServerError, "An internal server error has occurred.");
        }
    }
}
