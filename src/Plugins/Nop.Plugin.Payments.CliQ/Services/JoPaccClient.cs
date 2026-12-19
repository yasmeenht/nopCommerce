using System.Net.Http.Json;
using System.Text.Json;

namespace Nop.Plugin.Payments.CliQ.Services;

/// <summary>
/// Calls the JoPACC sandbox Payment Initiation Service (PIS) for CliQ transfers
/// </summary>
public class JoPaccClient
{
    private readonly HttpClient _client;

    public JoPaccClient(HttpClient client)
    {
        _client = client;
        _client.Timeout = TimeSpan.FromSeconds(20);
    }

    public async Task<(string MessageId, string InstructionId, string Status)> InitiateAsync(
        CliQPaymentSettings settings, decimal amount, string endToEndId, string remittance)
    {
        var amountValue = new { amount = Math.Round(amount, 3), currency = settings.Currency };

        var payload = new
        {
            groupHeader = new
            {
                batchBooking = "true",
                numberOfTrx = "1",
                paymentMethod = "DOMESTIC.CLIQ",
                totalTrxAmount = amountValue,
                batchPurpose = "PIS.IPS.Initiation.ecom"
            },
            instructionsInfo = new[]
            {
                new
                {
                    trxAmount = amountValue,
                    identifications = new { endToEnd = endToEndId },
                    remittanceInformation = new { unstructured = new[] { remittance } }
                }
            }
        };

        var url = settings.BaseUrl.TrimEnd('/') + settings.InitiationPath;
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("x-interactions-id", Guid.NewGuid().ToString());
        request.Headers.Add("x-idempotency-key", Guid.NewGuid().ToString());
        request.Content = JsonContent.Create(payload);

        using var response = await _client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"JoPACC HTTP {(int)response.StatusCode}: {body}");

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        string instructionId = null;
        if (root.TryGetProperty("instructionsInfo", out var instructions)
            && instructions.ValueKind == JsonValueKind.Array
            && instructions.GetArrayLength() > 0
            && instructions[0].TryGetProperty("instructionId", out var instruction))
            instructionId = instruction.GetString();

        var messageId = root.TryGetProperty("messageId", out var m) ? m.GetString() : null;
        var status = root.TryGetProperty("totalResult", out var s) ? s.GetString() : null;

        return (messageId, instructionId, status);
    }
}
