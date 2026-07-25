using ESoft.CRM.API.Contracts.V1;
using ESoft.CRM.Application.Commands;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Esoft.Core.Security;

namespace ESoft.CRM.API.Controllers
{
    [ApiController]
    [Route("api/v1/customers")]
    [Authorize(Policy = EsoftPolicies.CustomersManageOwn)]
    public class CustomersController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentPrincipal _currentPrincipal;

        public CustomersController(IMediator mediator, ICurrentPrincipal currentPrincipal)
        {
            _mediator = mediator;
            _currentPrincipal = currentPrincipal;
        }


        [HttpPost]
        public async Task<ActionResult<CustomerResponse>> Create(
            RegisterCustomerRequest request,
            CancellationToken cancellationToken)
        {
            if (_currentPrincipal.CustomerId is not { } customerId) return Forbid();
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
