using System.Xml;

sealed class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            if (HttpMethods.IsPost(context.Request.Method) && context.Request.Headers["X-Lab3"] != "1")
            {
                context.Response.StatusCode = 400;
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "Отсутствует заголовок запроса приложения."
                });
                return;
            }
            await next(context);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or XmlException or BadHttpRequestException)
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new
            {
                error = exception.Message
            });
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Ошибка обработки {Path}", context.Request.Path);
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Внутренняя ошибка сервера. Подробности записаны в журнал."
            });
        }
    }
}

