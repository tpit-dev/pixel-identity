using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Pixel.Identity.Shared.Models
{
    public static class OperationResultExtensions
    {
        /// <summary>
        /// Minimal mirror of RFC 7807 ProblemDetails / ValidationProblemDetails.
        /// </summary>
        private sealed class ProblemPayload
        {
            [JsonPropertyName("title")]
            public string? Title { get; set; }

            [JsonPropertyName("detail")]
            public string? Detail { get; set; }

            [JsonPropertyName("errors")]
            public Dictionary<string, string[]>? Errors { get; set; }
        }

        /// <summary>
        /// Converts a response to an <see cref="OperationResult"/>. Never throws for any status or body content.
        /// </summary>
        public static async Task<OperationResult> ReadAsOperationResultAsync(this HttpResponseMessage response, CancellationToken cancellationToken = default)
        {
            if (response.IsSuccessStatusCode)
            {
                return OperationResult.Success(response.StatusCode);
            }

            var messages = await ReadErrorMessagesAsync(response, cancellationToken);
            return OperationResult.Failed(response.StatusCode, messages);
        }

        /// <summary>
        /// Reads the body as <typeparamref name="T"/> on success; otherwise returns a failed result.
        /// </summary>
        public static async Task<OperationResult<T>> ReadAsOperationResultAsync<T>(this HttpResponseMessage response, CancellationToken cancellationToken = default)
        {
            if (!response.IsSuccessStatusCode)
            {
                return OperationResult<T>.Failed(response.StatusCode, await ReadErrorMessagesAsync(response, cancellationToken));
            }
            try
            {
                var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
                return OperationResult<T>.Success(value!, response.StatusCode);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                return OperationResult<T>.Failed(response.StatusCode, "Response could not be read.");
            }
        }

        private static async Task<IReadOnlyList<string>> ReadErrorMessagesAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            ProblemPayload? problem = null;
            try
            {
                problem = await response.Content.ReadFromJsonAsync<ProblemPayload>(cancellationToken);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException)
            {
                // empty or non JSON body; fall back to status text below
            }

            var messages = problem?.Errors?.Values.SelectMany(v => v).Where(m => !string.IsNullOrWhiteSpace(m)).ToList();
            if (messages is { Count: > 0 })
            {
                return messages;
            }
            if (!string.IsNullOrWhiteSpace(problem?.Detail))
            {
                return [problem.Detail];
            }
            if (!string.IsNullOrWhiteSpace(problem?.Title))
            {
                return [problem.Title];
            }
            return [response.ReasonPhrase ?? response.StatusCode.ToString()];
        }
    }
}
