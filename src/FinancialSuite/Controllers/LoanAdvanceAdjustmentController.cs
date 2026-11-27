using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Create;
using FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Delete;
using FinancialSuite.Application.LoanAdvanceAdjustment.Commands.Update;
using FinancialSuite.Application.LoanAdvanceAdjustment.Queries.GetById;

namespace FinancialSuite.API.Controllers
{
    // Withdrawals from and deposits to a loan's advance (outside the monthly payments).
    [ApiController]
    [Authorize]
    [Route("api/loan-advance-adjustments")]
    public class LoanAdvanceAdjustmentController(IMediator mediator) : ControllerBase
    {
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById([FromRoute]Guid id)
        {
            return Ok(await mediator.Send(new GetByIdLoanAdvanceAdjustmentQuery(id)));
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateLoanAdvanceAdjustmentCommand command)
        {
            var id = await mediator.Send(command);
            return CreatedAtAction(nameof(GetById), new { id }, null);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update([FromRoute]Guid id, UpdateLoanAdvanceAdjustmentCommand command)
        {
            command.LoanAdvanceAdjustmentId = id;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete([FromRoute]Guid id)
        {
            await mediator.Send(new DeleteLoanAdvanceAdjustmentCommand(id));
            return NoContent();
        }
    }
}
