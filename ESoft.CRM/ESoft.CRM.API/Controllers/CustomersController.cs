using ESoft.CRM.API.Contracts.V1;
using ESoft.CRM.Application.Commands;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace ESoft.CRM.API.Controllers
{
    [ApiController]
    [Route("api/v1/customers")]
    public class CustomersController : ControllerBase
    {
        private readonly IMediator _mediator;

        public CustomersController(IMediator mediator)
        {
            _mediator = mediator;
        }


        [HttpPost]
        public async Task<ActionResult<CustomerResponse>> Create(
            RegisterCustomerRequest request,
            CancellationToken cancellationToken)
        {
            var customer = await _mediator.Send(new RegisterCustomerCommand
            {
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
