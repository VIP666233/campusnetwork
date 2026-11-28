using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace CampusNet
{
    // Background checks never open a browser or submit portal credentials.
    internal static class NetworkProbe
    {
        internal static async Task<bool> ConfirmOfflineAsync(Func<Task<bool>> check, Func<Task> delay)
        {
            if (await check()) return false;
            await delay();
            return !await check();
        }

        internal static async Task<bool> IsOnlineAsync(string url, CancellationToken token, HttpMessageHandler handler = null)
        {
            var expected = new Uri(Settings.NormalizeVerificationUrl(url));
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
            using (var client = new HttpClient(handler ?? new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }))
            {
                timeout.CancelAfter(10000);
                var current = expected;
                try
                {
                    for (int count = 0; count < 6; count++)
                    {
                        token.ThrowIfCancellationRequested();
                        using (var request = new HttpRequestMessage(HttpMethod.Get, current))
                        {
                            request.Headers.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoCache = true, NoStore = true };
                            using (var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token))
                            {
                                int status = (int)response.StatusCode;
                                if (status >= 200 && status < 300) return true;
                                if (status < 300 || status >= 400 || response.Headers.Location == null) return false;
                                current = new Uri(current, response.Headers.Location);
                                // Captive portal redirects and HTTPS downgrades are offline.
                                if (!ConnectivityCheck.IsExpectedUrl(expected, current) || current.Port != expected.Port) return false;
                            }
                        }
                    }
                }
                catch (OperationCanceledException) { token.ThrowIfCancellationRequested(); }
                catch (HttpRequestException) { }
                return false;
            }
        }
    }
}
