using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialSuite.Application.LoanAdvanceDeduction.Commands.Reverse;

namespace FinancialSuite.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/loan-advance-deductions")]
    public class LoanAdvanceDeductionController(IMediator mediator) : ControllerBase
    {
        // Deductions are created automatically and never deleted; a reversal keeps the row as history.
        [HttpPatch("reverse/{id}")]
        public async Task<IActionResult> Reverse([FromRoute]Guid id, ReverseLoanAdvanceDeductionCommand command)
        {
            command.LoanAdvanceDeductionId = id;
            await mediator.Send(command);
            return NoContent();
        }
    }
}
