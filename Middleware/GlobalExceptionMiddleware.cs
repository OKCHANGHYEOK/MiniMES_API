using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using MiniMES_API.DTOs;

namespace MiniMES_API.Middleware;

public class ApiException : Exception
{
    public int ResponseCode { get; }

    public ApiException(string message, int responseCode = StatusCodes.Status500InternalServerError)
        : base(message)
    {
        ResponseCode = responseCode;
    }

    public ApiException(int responseCode, string message)
        : this(message, responseCode)
    {
    }
}

public sealed class ApiException<T> : ApiException
{
    public ApiException(string message, int responseCode = 500) : base(message, responseCode)
    {
    }

    public ApiException(int responseCode, string message)
    : base(message, responseCode)
    {
    }
}

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation("요청이 취소되었습니다. Path: {Path}", context.Request.Path);
        }
        catch (ApiException apiException)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogError(apiException, "응답이 시작된 후 API 예외가 발생했습니다. Path: {Path}", context.Request.Path);
                throw;
            }

            await WriteErrorResponseAsync(context, apiException);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogError(exception, "응답이 시작된 후 예외가 발생했습니다. Path: {Path}", context.Request.Path);
                throw;
            }

            await WriteErrorResponseAsync(context, exception);
        }
    }

    private async Task WriteErrorResponseAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message) = exception switch
        {
            DbUpdateException =>
                (StatusCodes.Status409Conflict, "데이터 저장 중 충돌이 발생했습니다."),
            DbException =>
                (StatusCodes.Status503ServiceUnavailable, "데이터베이스에 일시적으로 연결할 수 없습니다."),
            ApiException apiException => GetErrorData(apiException),
            _ =>
                (StatusCodes.Status500InternalServerError, "서버에서 처리할 수 없는 오류가 발생했습니다.")
        };

        _logger.LogError(exception,
                         "처리되지 않은 예외가 발생했습니다. StatusCode: {StatusCode}, Path: {Path}",
                         statusCode,
                         context.Request.Path);

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        var response = DataResponse<object>.Failure(statusCode, message);
        await context.Response.WriteAsJsonAsync(response);
    }

    private static (int statusCode, string message) GetErrorData(ApiException exception)
    {
        return (exception.ResponseCode, exception.Message);
    }
}
