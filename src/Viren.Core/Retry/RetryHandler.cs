using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Viren.Core.Retry
{
    public class RetryHandler : DelegatingHandler
    {
        private readonly VirenRetryOptions _options;

        public RetryHandler(VirenRetryOptions options)
        {
            _options = options;
        }

        public RetryHandler(VirenRetryOptions options, HttpMessageHandler innerHandler) : base(innerHandler)
        {
            _options = options;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (_options == null || _options.MaxRetries <= 0)
            {
                return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            }

            // The content has to be buffered so it can be sent again on a retry.
            if (request.Content != null)
            {
                await request.Content.LoadIntoBufferAsync().ConfigureAwait(false);
            }

            for (var attempt = 0; ; attempt++)
            {
                var canRetry = attempt < _options.MaxRetries;
                HttpResponseMessage response = null;

                try
                {
                    response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
                }
                catch (HttpRequestException) when (canRetry)
                {
                }
                catch (OperationCanceledException) when (canRetry && !cancellationToken.IsCancellationRequested)
                {
                }

                if (response != null && (!canRetry || !IsTransient(response)))
                {
                    return response;
                }

                var delay = GetDelay(attempt, response);
                if (delay > _options.MaxDelay)
                {
                    return response;
                }

                response?.Dispose();
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
        }

        private static bool IsTransient(HttpResponseMessage response)
        {
            var statusCode = (int)response.StatusCode;
            switch (statusCode)
            {
                case 408:
                case 429:
                case 500:
                case 502:
                case 503:
                case 504:
                    return true;
                default:
                    return IsCloudflareError(statusCode);
            }
        }

        private static bool IsCloudflareError(int statusCode)
        {
            return statusCode >= 520 && statusCode <= 527;
        }

        private TimeSpan GetDelay(int attempt, HttpResponseMessage response)
        {
            var retryAfter = GetRetryAfter(response);
            if (retryAfter.HasValue)
            {
                return retryAfter.Value;
            }

            var delay = _options.BaseDelay.TotalMilliseconds * Math.Pow(2, attempt);
            return TimeSpan.FromMilliseconds(Math.Min(delay, _options.MaxDelay.TotalMilliseconds));
        }

        private static TimeSpan? GetRetryAfter(HttpResponseMessage response)
        {
            var retryAfter = response?.Headers.RetryAfter;
            if (retryAfter == null)
            {
                return null;
            }

            if (retryAfter.Delta.HasValue)
            {
                return retryAfter.Delta.Value;
            }

            if (retryAfter.Date.HasValue)
            {
                var delay = retryAfter.Date.Value - DateTimeOffset.UtcNow;
                return delay > TimeSpan.Zero ? delay : TimeSpan.Zero;
            }

            return null;
        }
    }
}
