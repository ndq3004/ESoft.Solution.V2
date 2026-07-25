using ESoft.CRM.API.Contracts.V1;
using ESoft.CRM.Application.Commands;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Esoft.Core.Security;
using ESoft.Authorization.Abstractions;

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

        public CustomersController(
            IMediator mediator,
            ICurrentPrincipal currentPrincipal,
            IAuthorizationService authorization)
        {
            _mediator = mediator;
            _currentPrincipal = currentPrincipal;
            _authorization = authorization;
        }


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
