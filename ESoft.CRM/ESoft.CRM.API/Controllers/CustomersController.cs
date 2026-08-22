using ESoft.CRM.API.Contracts.V1;
using ESoft.CRM.Application.Commands;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Esoft.Core.Security;
using ESoft.Authorization.Abstractions;
using ESoft.CRM.Infrastructure.Persistence;
using ESoft.CRM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ESoft.CRM.API.Controllers
{
    [ApiController]
    [Route("api/v1/customers")]
    [Authorize]
    public class CustomersController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentPrincipal _currentPrincipal;
        private readonly IAuthorizationService _authorization;
        private readonly WriteDbContext _db;

        public CustomersController(
            IMediator mediator,
            ICurrentPrincipal currentPrincipal,
            IAuthorizationService authorization,
            WriteDbContext db)
        {
            _mediator = mediator;
            _currentPrincipal = currentPrincipal;
            _authorization = authorization;
            _db = db;
        }

        [HttpGet("me")]
        public async Task<ActionResult<ProfileResponse>> GetMe(CancellationToken cancellationToken)
        {
            if (_currentPrincipal.CustomerId is not { } customerId) return Forbid();
            var customer = await _db.Customers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == customerId, cancellationToken);
            return customer is null ? NotFound() : Ok(new ProfileResponse(customer.Id, customer.Name, customer.Email, customer.Version));
        }

        [HttpPut("me")]
        public async Task<ActionResult<ProfileResponse>> UpdateMe(UpdateProfileRequest request, CancellationToken cancellationToken)
        {
            if (_currentPrincipal.CustomerId is not { } customerId) return Forbid();
            var customer = await _db.Customers.SingleOrDefaultAsync(x => x.Id == customerId, cancellationToken);
            if (customer is null) { customer = new Customer(customerId, request.Name, request.Email); _db.Customers.Add(customer); }
            else customer.UpdateProfile(request.Name, request.Email);
            await _db.SaveChangesAsync(cancellationToken);
            return Ok(new ProfileResponse(customer.Id, customer.Name, customer.Email, customer.Version));
        }

        [HttpGet("me/addresses")]
        public async Task<ActionResult<IReadOnlyList<AddressResponse>>> GetAddresses(CancellationToken cancellationToken)
        {
            if (_currentPrincipal.CustomerId is not { } customerId) return Forbid();
            var addresses = await _db.CustomerAddresses.AsNoTracking().Where(x => x.CustomerId == customerId).OrderBy(x => x.Label).Select(x => new AddressResponse(x.Id, x.Label, x.Recipient, x.Line1, x.City, x.PostalCode, x.CountryCode, x.CanShip, x.CanBill, x.IsDefaultShipping, x.IsDefaultBilling)).ToListAsync(cancellationToken);
            return Ok(addresses);
        }

        [HttpPost("me/addresses")]
        public async Task<ActionResult<AddressResponse>> AddAddress(AddressRequest request, CancellationToken cancellationToken)
        {
            if (_currentPrincipal.CustomerId is not { } customerId) return Forbid();
            var customer = await _db.Customers.Include(x => x.Addresses).SingleOrDefaultAsync(x => x.Id == customerId, cancellationToken);
            if (customer is null) return NotFound();
            var address = customer.AddAddress(request.Label, request.Recipient, request.Line1, request.City, request.PostalCode, request.CountryCode, request.CanShip, request.CanBill);
            await _db.SaveChangesAsync(cancellationToken);
            return Created($"/api/v1/customers/me/addresses/{address.Id}", ToResponse(address));
        }

        [HttpPost("me/addresses/{addressId:guid}/default-shipping")]
        public Task<IActionResult> SetDefaultShipping(Guid addressId, CancellationToken cancellationToken) => SetDefault(addressId, true, cancellationToken);

        [HttpPost("me/addresses/{addressId:guid}/default-billing")]
        public Task<IActionResult> SetDefaultBilling(Guid addressId, CancellationToken cancellationToken) => SetDefault(addressId, false, cancellationToken);

        private async Task<IActionResult> SetDefault(Guid addressId, bool shipping, CancellationToken cancellationToken)
        {
            if (_currentPrincipal.CustomerId is not { } customerId) return Forbid();
            var customer = await _db.Customers.Include(x => x.Addresses).SingleOrDefaultAsync(x => x.Id == customerId, cancellationToken);
            if (customer is null) return NotFound();
            try { if (shipping) customer.SetDefaultShipping(addressId); else customer.SetDefaultBilling(addressId); await _db.SaveChangesAsync(cancellationToken); return NoContent(); }
            catch (InvalidOperationException) { return NotFound(); }
        }

        private static AddressResponse ToResponse(CustomerAddress address) => new(address.Id, address.Label, address.Recipient, address.Line1, address.City, address.PostalCode, address.CountryCode, address.CanShip, address.CanBill, address.IsDefaultShipping, address.IsDefaultBilling);


        [HttpPost]
        public async Task<ActionResult<CustomerResponse>> Create(
            RegisterCustomerRequest request,
            CancellationToken cancellationToken)
        {
            if (_currentPrincipal.CustomerId is not { } customerId) return Forbid();
            var authorizationResult = await _authorization.AuthorizeAsync(
                User,
                AuthorizationResources.Customer(customerId),
                EsoftPolicies.CustomersCreate);
            if (!authorizationResult.Succeeded) return Forbid();
            var customer = await _mediator.Send(new RegisterCustomerCommand
            {
                Id = customerId,
                Name = request.Name,
                Email = request.Email,
                Address = request.Address
            }, cancellationToken);

            var response = new CustomerResponse(
                customer.Id,
                customer.Name,
                customer.Email,
                customer.Address);

            return Created($"/api/v1/customers/{customer.Id}", response);
        }
    }
}
