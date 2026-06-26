namespace Cbrain.DTOs.Common
{
    public class ApiResponse
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public List<ApiError>? Errors { get; set; }

        public static ApiResponse Ok(string? message = null)
            => new ApiResponse
            {
                Success = true,
                Message = message,
                Errors = null
            };

        public static ApiResponse Fail(string message, List<ApiError>? errors = null)
            => new ApiResponse
            {
                Success = false,
                Message = message,
                Errors = errors
            };
    }

    public class ApiResponse<T> : ApiResponse
    {
        public T? Data { get; set; }

        public static ApiResponse<T> Ok(T data, string? message = null)
            => new ApiResponse<T>
            {
                Success = true,
                Data = data,
                Message = message,
                Errors = null
            };

        public static ApiResponse<T> Fail(string message, List<ApiError>? errors = null)
            => new ApiResponse<T>
            {
                Success = false,
                Data = default,
                Message = message,
                Errors = errors
            };
    }

    public class ApiError
    {
        public string Code { get; set; } = string.Empty;         // e.g. "VALIDATION_ERROR"
        public string Description { get; set; } = string.Empty;  // human-readable message
    }

    public class PagedResult<T>
    {
        public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
        public int PageNumber { get; set; }      
        public int PageSize { get; set; }
        public int TotalCount { get; set; }

        public int TotalPages =>
            PageSize <= 0
                ? 0
                : (int)Math.Ceiling(TotalCount / (double)PageSize);

        public bool HasNext => PageNumber < TotalPages;
        public bool HasPrevious => PageNumber > 1;
    }
}
