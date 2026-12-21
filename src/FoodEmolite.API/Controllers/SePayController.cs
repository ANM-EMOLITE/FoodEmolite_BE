using FoodEmolite.Application.Permissions;
using FoodEmolite.API.Filters;
using FoodEmolite.Application.DTOs.SePay;
using FoodEmolite.Application.Interfaces;
using FoodEmolite.Shared.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Text.Json;

namespace FoodEmolite.API.Controllers;

[ApiController]
[Authorize]
[AgentValidation]
[Route("api/sepay")]
public class SePayController : BaseApiController
{
    private readonly ISePayService _sePayService;

    public SePayController(ISePayService sePayService)
    {
        _sePayService = sePayService;
    }

    [RequirePermission(Permission.BankView)]
    [HttpGet("status")]
    public async Task<IActionResult> GetStatus()
        => Ok(await _sePayService.GetStatusAsync(CurrentUserId!.Value));

    [Transactional]
    [HttpPost("key")]
    public async Task<IActionResult> GenerateKey()
        => Ok(await _sePayService.GenerateKeyAsync(CurrentUserId!.Value));

    [HttpPut("token")]
    public async Task<IActionResult> SaveApiToken([FromBody] SaveSePayTokenRequestDto request)
        => Ok(await _sePayService.SaveApiTokenAsync(CurrentUserId!.Value, request));

    [Transactional]
    [HttpDelete("key")]
    public async Task<IActionResult> Disconnect()
        => Ok(await _sePayService.DisconnectAsync(CurrentUserId!.Value));

    [RequirePermission(Permission.BankView)]
    [HttpPost("transactions/search")]
    public async Task<IActionResult> SearchTransactions([FromBody] BaseSearchRequest<SePayTransactionSearchRequest> request)
        => Ok(await _sePayService.SearchTransactionsAsync(CurrentUserId!.Value, request));

    [RequirePermission(Permission.BankHandle)]
    [HttpPut("transactions/{id}/handled")]
    public async Task<IActionResult> MarkHandled(long id)
        => Ok(await _sePayService.MarkHandledAsync(CurrentUserId!.Value, id));

    [RequirePermission(Permission.BankSync)]
    [HttpPost("transactions/sync")]
    public async Task<IActionResult> SyncTransactions([FromBody] SyncSePayTransactionsRequestDto request)
        => Ok(await _sePayService.SyncTransactionsAsync(CurrentUserId!.Value, request));

    [AllowAnonymous]
    [RequestSizeLimit(64 * 1024)]
    [HttpPost("/api/payments/sepay/webhook")]
    public async Task<IActionResult> Webhook()
    {
        var storeRefCode = await _sePayService.GetStoreByAuthorizationAsync(Request.Headers.Authorization);

        if (storeRefCode is null)
            return Unauthorized(new { success = false });

        using var reader = new StreamReader(Request.Body);
        var raw = await reader.ReadToEndAsync();
        SePayNotificationDto notification;

        try
        {
            using var document = JsonDocument.Parse(raw);
            var json = document.RootElement;

            string? Text(string name) => json.TryGetProperty(name, out var value) && value.ValueKind is JsonValueKind.String or JsonValueKind.Number ? value.ToString() : null;

            notification = new SePayNotificationDto
            {
                TransactionId = Text("id") ?? string.Empty,
                Gateway = Text("gateway"),
                AccountNumber = string.IsNullOrWhiteSpace(Text("subAccount")) ? Text("accountNumber") : Text("subAccount"),
                Content = Text("content"),
                TransferType = Text("transferType"),
                ReferenceCode = Text("referenceCode"),
                TransactionDate = Text("transactionDate"),
                Amount = decimal.TryParse(Text("transferAmount"), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) && amount < 1_000_000_000_000 ? amount : 0,
                RawData = raw
            };
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return BadRequest(new { success = false });
        }

        if (notification.TransactionId == string.Empty)
            return BadRequest(new { success = false });

        await _sePayService.HandleNotificationAsync(storeRefCode, notification);

        return Ok(new { success = true });
    }
}
