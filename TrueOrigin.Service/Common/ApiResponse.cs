using Microsoft.AspNetCore.Mvc;

namespace TrueOrigin.Service.Common
{
    public class ApiResponse<T>
    {
        public bool Success { get; init; }
        public T? Data { get; init; }
        public ApiError? Error { get; init; }
    }

    public class ApiResponseVoid
    {
        public bool Success { get; init; }
        public ApiError? Error { get; init; }
    }

    public static class ApiResponse
    {
        public static ActionResult<T> Ok<T>(T data)
        {
            var response = new ApiResponse<T>()
            {
                Success = true,
                Data = data,
            };

            return new ObjectResult(response)
            {
                StatusCode = 200
            };
        }
        public static ActionResult Ok()
        {
            var response = new ApiResponseVoid()
            {
                Success = true,
            };

            return new ObjectResult(response)
            {
                StatusCode = 200
            };
        }

        public static ActionResult<T> Fail<T>(string code, string message, int status, bool retryable = false)
        {
            var response = new ApiResponse<T>()
            {
                Success = false,
                Error = new ApiError { Code = code, Message = message, Retryable = retryable }
            };

            return new ObjectResult(response)
            {
                StatusCode = status
            };
        }

        public static ActionResult<T> NotFound<T>(string resource) =>
            Fail<T>("not_found", $"Resource not found: {resource}", 404);

        public static ActionResult<T> BadRequest<T>(string code = "bad_request", string message = "Bad request") =>
            Fail<T>(code, message, 400);

        public static ActionResult<T> InternalError<T>(string message) =>
            Fail<T>("internal_error", $"Unexpected error: {message}", 500, retryable: true);
    }

    public class ApiError
    {
        public string Code { get; init; } = default!;
        public string Message { get; init; } = default!;
        public bool Retryable { get; init; }
    }
}
