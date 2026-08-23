using System.Net;
using System.Net.Http.Json;
using ESoft.Orders.Application;
using Microsoft.AspNetCore.Http;

namespace ESoft.Orders.Infrastructure.Checkout;

public sealed class HttpPromotionPricingProvider(HttpClient httpClient, IHttpContextAccessor contextAccessor) : IPromotionPricingProvider
{
    public async Task<PromotionPricingResult> EvaluateAsync(PromotionPricingRequest request, CancellationToken ct = default)
    {
        if (request.Codes.Count == 0) return new PromotionPricingResult(0m, false, [], []);
        using var response = await SendAsync(HttpMethod.Post, "api/v1/promotions/evaluate", ToEvaluation(request), ct);
        response.EnsureSuccessStatusCode(); var dto = await response.Content.ReadFromJsonAsync<EvaluationDto>(cancellationToken: ct) ?? throw new InvalidOperationException("Promotions returned an empty evaluation.");
        return new PromotionPricingResult(dto.DiscountTotal, dto.FreeShipping, dto.Applied.Where(x => x.PromotionId is not null && x.PromotionVersion is not null).Select(x => new AppliedPromotionPricing(x.PromotionId!.Value, x.Code, x.PromotionVersion!.Value, x.Discount, x.FreeShipping)).ToArray(), dto.Candidates.Where(x => !x.Eligible).Select(x => new PromotionRejection(x.Code, x.RejectionReason ?? "ineligible")).ToArray());
    }
    public async Task ReserveAsync(PromotionPricingRequest request, CancellationToken ct = default)
    {
        using var response = await SendAsync(HttpMethod.Post, "api/v1/promotions/redemptions/reserve", new { orderId = request.OrderId, customerId = request.CustomerId, evaluation = ToEvaluation(request) }, ct);
        if (response.StatusCode == HttpStatusCode.Conflict) throw new InvalidOperationException("Promotion reservation was rejected."); response.EnsureSuccessStatusCode();
    }
    public Task ConsumeAsync(Guid promotionId, Guid customerId, Guid orderId, CancellationToken ct = default) => TransitionAsync("consume", promotionId, customerId, orderId, ct);
    public Task ReleaseAsync(Guid promotionId, Guid customerId, Guid orderId, CancellationToken ct = default) => TransitionAsync("release", promotionId, customerId, orderId, ct);
    private async Task TransitionAsync(string action, Guid promotionId, Guid customerId, Guid orderId, CancellationToken ct) { using var response = await SendAsync(HttpMethod.Post, $"api/v1/promotions/redemptions/{action}", new { promotionId, customerId, orderId }, ct); response.EnsureSuccessStatusCode(); }
    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
        var authorization = contextAccessor.HttpContext?.Request.Headers.Authorization.ToString(); if (!string.IsNullOrWhiteSpace(authorization)) request.Headers.TryAddWithoutValidation("Authorization", authorization);
        var correlation = contextAccessor.HttpContext?.Response.Headers["X-Correlation-ID"].ToString(); if (!string.IsNullOrWhiteSpace(correlation)) request.Headers.TryAddWithoutValidation("X-Correlation-ID", correlation);
        return await httpClient.SendAsync(request, ct);
    }
    private static object ToEvaluation(PromotionPricingRequest x) => new { codes = x.Codes, subtotal = x.Subtotal, currency = x.Currency, calculationTimeUtc = x.EvaluatedAtUtc, customerId = x.CustomerId, lines = x.Lines.Select(l => new { productId = l.ProductId, lineSubtotal = l.LineSubtotal, categories = l.Categories }) };
    private sealed record EvaluationDto(decimal DiscountTotal, bool FreeShipping, IReadOnlyCollection<CandidateDto> Candidates, IReadOnlyCollection<CandidateDto> Applied);
    private sealed record CandidateDto(string Code, Guid? PromotionId, int? PromotionVersion, decimal Discount, bool Eligible, string? RejectionReason, bool FreeShipping);
}
