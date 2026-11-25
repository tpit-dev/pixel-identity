using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Pixel.Identity.Shared.Models
{
    /// <summary>
    /// Outcome of an API call. Immutable; create through <see cref="Success"/> or <see cref="Failed(HttpStatusCode, string)"/>.
    /// </summary>
    public class OperationResult
    {
        public HttpStatusCode StatusCode { get; }

        public IReadOnlyList<string> ErrorMessages { get; }

        public bool IsSuccess { get; }

        protected OperationResult(HttpStatusCode statusCode, bool isSuccess, IReadOnlyList<string> errorMessages)
        {
            StatusCode = statusCode;
            IsSuccess = isSuccess;
            ErrorMessages = errorMessages;
        }

        public static OperationResult Success(HttpStatusCode statusCode = HttpStatusCode.OK)
            => new(statusCode, true, []);

        public static OperationResult Failed(HttpStatusCode statusCode, string errorMessage)
            => new(statusCode, false, [errorMessage]);

        public static OperationResult Failed(HttpStatusCode statusCode, IEnumerable<string> errorMessages)
            => new(statusCode, false, [.. errorMessages]);

        /// <summary>
        /// Converts any <see cref="HttpResponseMessage"/> to a result. Never throws for non-success statuses or unreadable bodies.
        /// </summary>
        public static Task<OperationResult> FromResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken = default)
            => response.ReadAsOperationResultAsync(cancellationToken);

        public override string ToString()
        {
            if (IsSuccess)
            {
                return $"{StatusCode} success";
            }
            return $"{StatusCode} : {string.Join(';', ErrorMessages)}";
        }
    }

    /// <summary>
    /// <see cref="OperationResult"/> carrying a value on success.
    /// </summary>
    public class OperationResult<T> : OperationResult
    {
        public T? Value { get; }

        private OperationResult(HttpStatusCode statusCode, bool isSuccess, IReadOnlyList<string> errorMessages, T? value)
            : base(statusCode, isSuccess, errorMessages)
        {
            Value = value;
        }

        public static OperationResult<T> Success(T value, HttpStatusCode statusCode = HttpStatusCode.OK)
            => new(statusCode, true, [], value);

        public static new OperationResult<T> Failed(HttpStatusCode statusCode, string errorMessage)
            => new(statusCode, false, [errorMessage], default);

        public static new OperationResult<T> Failed(HttpStatusCode statusCode, IEnumerable<string> errorMessages)
            => new(statusCode, false, [.. errorMessages], default);
    }
}
