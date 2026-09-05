using ESoft.CRM.API.Contracts.V1;
using ESoft.CRM.Application.Commands;
using ESoft.CRM.Domain.Entities;
using ESoft.CRM.Infrastructure.Persistence;
using Esoft.Core.Security;
using ESoft.Authorization.Abstractions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ESoft.CRM.API.Controllers;

[ApiController, Route("api/v1/customers"), Authorize]
public sealed class CustomersController(IMediator mediator, ICurrentPrincipal principal, IAuthorizationService authorization, WriteDbContext db) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<ProfileResponse>> GetMe(CancellationToken ct)
    { var c = await Customer(false, ct); if (c is null) return NotFound(); Etag(c.Version); return Ok(Profile(c)); }

    [HttpPut("me")]
    public async Task<ActionResult<ProfileResponse>> UpdateMe(UpdateProfileRequest request, CancellationToken ct)
    {
        if (principal.CustomerId is not { } id) return Forbid();
        var c = await db.Customers.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { c = new Customer(id, request.Name, request.Email); db.Customers.Add(c); }
        else if (!Match(c.Version)) return Stale(); else c.UpdateProfile(request.Name, request.Email);
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { return Stale(); }
        Etag(c.Version); return Ok(Profile(c));
    }

    [HttpGet("me/preferences")]
    public async Task<ActionResult<PreferencesResponse>> GetPreferences(CancellationToken ct)
    { var c = await Customer(false, ct); if (c is null) return NotFound(); Etag(c.Version); return Ok(Prefs(c)); }

    [HttpPut("me/preferences")]
    public async Task<ActionResult<PreferencesResponse>> UpdatePreferences(UpdatePreferencesRequest request, CancellationToken ct)
    {
        var c = await Customer(true, ct); if (c is null) return NotFound(); if (!Match(c.Version)) return Stale();
        c.UpdatePreferences(request.Locale, request.MarketingEmailsEnabled, request.WishlistPriceDropEmailsEnabled, request.WishlistBackInStockEmailsEnabled);
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { return Stale(); }
        Etag(c.Version); return Ok(Prefs(c));
    }

    [HttpGet("me/addresses")]
    public async Task<ActionResult<IReadOnlyList<AddressResponse>>> Addresses(CancellationToken ct)
    {
        if (principal.CustomerId is not { } id) return Forbid();
        return Ok(await db.CustomerAddresses.AsNoTracking().Where(x => x.CustomerId == id).OrderBy(x => x.Label).Select(x => ToResponse(x)).ToListAsync(ct));
    }

    [HttpGet("me/addresses/{id:guid}")]
    public async Task<ActionResult<AddressResponse>> Address(Guid id, CancellationToken ct)
    { var a = await FindAddress(id, ct); if (a is null) return NotFound(); Etag(a.Version); return Ok(ToResponse(a)); }

    [HttpPost("me/addresses")]
    public async Task<ActionResult<AddressResponse>> AddAddress(AddressRequest r, CancellationToken ct)
    {
        var c = await Customer(true, ct); if (c is null) return NotFound();
        var a = c.AddAddress(r.Label, r.Recipient, r.Line1, r.City, r.PostalCode, r.CountryCode, r.CanShip, r.CanBill);
        await db.SaveChangesAsync(ct); Etag(a.Version); return Created($"/api/v1/customers/me/addresses/{a.Id}", ToResponse(a));
    }

    [HttpPut("me/addresses/{id:guid}")]
    public async Task<ActionResult<AddressResponse>> UpdateAddress(Guid id, AddressRequest r, CancellationToken ct)
    {
        var c = await Customer(true, ct); var a = c?.Addresses.SingleOrDefault(x => x.Id == id); if (a is null) return NotFound(); if (!Match(a.Version)) return Stale();
        c!.UpdateAddress(id, r.Label, r.Recipient, r.Line1, r.City, r.PostalCode, r.CountryCode, r.CanShip, r.CanBill);
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { return Stale(); }
        Etag(a.Version); return Ok(ToResponse(a));
    }

    [HttpDelete("me/addresses/{id:guid}")]
    public async Task<IActionResult> DeleteAddress(Guid id, CancellationToken ct)
    {
        var c = await Customer(true, ct); var a = c?.Addresses.SingleOrDefault(x => x.Id == id); if (a is null) return NotFound(); if (!Match(a.Version)) return Stale();
        c!.DeleteAddress(id); try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { return Stale(); } return NoContent();
    }

    [HttpPost("me/addresses/{id:guid}/default-shipping")]
    public Task<IActionResult> DefaultShipping(Guid id, CancellationToken ct) => Default(id, true, ct);
    [HttpPost("me/addresses/{id:guid}/default-billing")]
    public Task<IActionResult> DefaultBilling(Guid id, CancellationToken ct) => Default(id, false, ct);

    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> Create(RegisterCustomerRequest r, CancellationToken ct)
    {
        if (principal.CustomerId is not { } id || !(await authorization.AuthorizeAsync(User, AuthorizationResources.Customer(id), EsoftPolicies.CustomersCreate)).Succeeded) return Forbid();
        var c = await mediator.Send(new RegisterCustomerCommand { Id = id, Name = r.Name, Email = r.Email, Address = r.Address }, ct);
        return Created($"/api/v1/customers/{c.Id}", new CustomerResponse(c.Id, c.Name, c.Email, c.Address));
    }

    private async Task<IActionResult> Default(Guid id, bool shipping, CancellationToken ct)
    {
        var c = await Customer(true, ct); var a = c?.Addresses.SingleOrDefault(x => x.Id == id); if (a is null) return NotFound(); if (!Match(a.Version)) return Stale();
        try { if (shipping) c!.SetDefaultShipping(id); else c!.SetDefaultBilling(id); await db.SaveChangesAsync(ct); return NoContent(); }
        catch (DbUpdateConcurrencyException) { return Stale(); } catch (InvalidOperationException) { return NotFound(); }
    }
    private async Task<Customer?> Customer(bool tracked, CancellationToken ct)
    { if (principal.CustomerId is not { } id) return null; IQueryable<Customer> q = db.Customers; if (!tracked) q = q.AsNoTracking(); return await q.Include(x => x.Addresses).SingleOrDefaultAsync(x => x.Id == id, ct); }
    private async Task<CustomerAddress?> FindAddress(Guid id, CancellationToken ct) => principal.CustomerId is { } customerId ? await db.CustomerAddresses.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.CustomerId == customerId, ct) : null;
    private bool Match(long version) => Request.Headers.IfMatch.Any(x => x.Trim('"') == version.ToString());
    private ActionResult Stale() => Conflict(new ProblemDetails { Title = "The resource was changed by another request.", Status = StatusCodes.Status409Conflict });
    private void Etag(long version) => Response.Headers.ETag = $"\"{version}\"";
    private static ProfileResponse Profile(Customer x) => new(x.Id, x.Name, x.Email, x.Version);
    private static PreferencesResponse Prefs(Customer x) => new(x.Locale, x.MarketingEmailsEnabled, x.Version, x.WishlistPriceDropEmailsEnabled, x.WishlistBackInStockEmailsEnabled);
    private static AddressResponse ToResponse(CustomerAddress x) => new(x.Id, x.Label, x.Recipient, x.Line1, x.City, x.PostalCode, x.CountryCode, x.CanShip, x.CanBill, x.IsDefaultShipping, x.IsDefaultBilling, x.Version);
}
