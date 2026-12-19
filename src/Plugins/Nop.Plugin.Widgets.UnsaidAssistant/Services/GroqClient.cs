using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Nop.Services.Logging;

namespace Nop.Plugin.Widgets.UnsaidAssistant.Services;

/// <summary>
/// Talks to Groq's OpenAI-compatible chat endpoint.
/// Tries the primary model, then the fallback model. A model that was rate-limited is skipped until Groq's retry-after passes.
/// The API key is read from the server environment variable UNSAID_GROQ_API_KEY and is never sent to the browser or logged.
/// </summary>
public class GroqClient
{
    public const string ApiKeyVariable = "UNSAID_GROQ_API_KEY";
    private const string Endpoint = "https://api.groq.com/openai/v1/chat/completions";

    private static readonly HttpClient _http = new() { Timeout = Timeout.InfiniteTimeSpan };
    private static readonly ConcurrentDictionary<string, DateTime> _coolDownUntil = new();

    private readonly ILogger _logger;

    public GroqClient(ILogger logger)
    {
        _logger = logger;
    }

    public static string ApiKey =>
        Environment.GetEnvironmentVariable(ApiKeyVariable)
        ?? Environment.GetEnvironmentVariable(ApiKeyVariable, EnvironmentVariableTarget.User);

    public static bool HasApiKey => !string.IsNullOrWhiteSpace(ApiKey);

    /// <summary>Returns (json content, model used) or (null, null) when every model failed</summary>
    public async Task<(string Content, string Model)> CompleteAsync(IEnumerable<string> models, string system, IList<(string Role, string Text)> messages, int timeoutSeconds)
    {
        var key = ApiKey;
        if (string.IsNullOrWhiteSpace(key))
            return (null, null);

        foreach (var model in models.Where(m => !string.IsNullOrWhiteSpace(m)).Distinct())
        {
            if (_coolDownUntil.TryGetValue(model, out var until) && until > DateTime.UtcNow)
                continue;

            // first try JSON mode; if the model rejects that option, retry once as plain text
            foreach (var jsonMode in new[] { true, false })
            {
                var (status, content, retryAfter) = await SendAsync(key, model, system, messages, jsonMode, timeoutSeconds);
                if (status == HttpStatusCode.OK && !string.IsNullOrWhiteSpace(content))
                    return (content, model);

                if (status == HttpStatusCode.BadRequest && jsonMode)
                    continue; // retry without response_format

                if (status == HttpStatusCode.TooManyRequests || (int)status == 498 || status == HttpStatusCode.ServiceUnavailable)
                    _coolDownUntil[model] = DateTime.UtcNow + (retryAfter ?? TimeSpan.FromSeconds(30));

                if (status == HttpStatusCode.Unauthorized)
                    return (null, null); // bad key: the fallback model would fail the same way

                break; // go to the next model
            }
        }
        return (null, null);
    }

    private async Task<(HttpStatusCode Status, string Content, TimeSpan? RetryAfter)> SendAsync(string key, string model, string system,
        IList<(string Role, string Text)> messages, bool jsonMode, int timeoutSeconds)
    {
        var msgs = new List<object> { new { role = "system", content = system } };
        msgs.AddRange(messages.Select(m => new { role = m.Role, content = m.Text }));

        var body = new Dictionary<string, object>
        {
            ["model"] = model,
            ["messages"] = msgs,
            ["temperature"] = 0.4,
            ["max_completion_tokens"] = 900,
            ["reasoning_effort"] = "low",       // gpt-oss: keep thinking short to save free-tier tokens
            ["include_reasoning"] = false        // don't send the model's private reasoning back
        };
        if (jsonMode)
            body["response_format"] = new { type = "json_object" };

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, Endpoint)
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);

            using var resp = await _http.SendAsync(req, cts.Token);
            var json = await resp.Content.ReadAsStringAsync(cts.Token);

            if (!resp.IsSuccessStatusCode)
            {
                TimeSpan? retry = resp.Headers.RetryAfter?.Delta;
                if (retry == null && resp.Headers.TryGetValues("retry-after", out var vals) && double.TryParse(vals.FirstOrDefault(), out var secs))
                    retry = TimeSpan.FromSeconds(secs);
                // log only the status and the error type – never the key or the shopper's message
                await _logger.WarningAsync($"UNSAID assistant: Groq model {model} returned {(int)resp.StatusCode} {ErrorType(json)}");
                return (resp.StatusCode, null, retry);
            }

            using var doc = JsonDocument.Parse(json);
            var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
            return (HttpStatusCode.OK, content, null);
        }
        catch (OperationCanceledException)
        {
            await _logger.WarningAsync($"UNSAID assistant: Groq model {model} timed out after {timeoutSeconds}s");
            return (HttpStatusCode.RequestTimeout, null, null);
        }
        catch (Exception ex)
        {
            await _logger.WarningAsync($"UNSAID assistant: Groq model {model} failed: {ex.GetType().Name}");
            return (HttpStatusCode.InternalServerError, null, null);
        }
    }

    private static string ErrorType(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var e = doc.RootElement.GetProperty("error");
            var type = e.TryGetProperty("type", out var t) ? t.GetString() : "";
            var msg = e.TryGetProperty("message", out var m) ? m.GetString() : "";
            return $"{type}: {StoreKnowledge.Truncate(msg, 160)}";
        }
        catch { return ""; }
    }
}
