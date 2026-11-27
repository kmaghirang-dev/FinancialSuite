using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialSuite.Application.LoanPayment.Commands.Create;
using FinancialSuite.Application.LoanPayment.Commands.Delete;
using FinancialSuite.Application.LoanPayment.Commands.Update;
using FinancialSuite.Application.LoanPayment.Queries.GetById;

namespace FinancialSuite.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/loan-payments")]
    public class LoanPaymentController(IMediator mediator) : ControllerBase
    {
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById([FromRoute]Guid id)
        {
            return Ok(await mediator.Send(new GetByIdLoanPaymentQuery(id)));
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateLoanPaymentCommand command)
        {
            var id = await mediator.Send(command);
            return CreatedAtAction(nameof(GetById), new { id }, null);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update([FromRoute]Guid id, UpdateLoanPaymentCommand command)
        {
            command.LoanPaymentId = id;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete([FromRoute]Guid id)
        {
            await mediator.Send(new DeleteLoanPaymentCommand(id));
            return NoContent();
        }
    }
}
