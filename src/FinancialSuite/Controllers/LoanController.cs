using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialSuite.Application.Loan.Commands.ApplyAdvance;
using FinancialSuite.Application.Loan.Commands.Create;
using FinancialSuite.Application.Loan.Commands.Toggle;
using FinancialSuite.Application.Loan.Commands.Update;
using FinancialSuite.Application.Loan.Queries.GetAll;
using FinancialSuite.Application.Loan.Queries.GetById;
using FinancialSuite.Application.Loan.Queries.GetOverview;

namespace FinancialSuite.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/loans")]
    public class LoanController(IMediator mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] GetAllLoanQuery query)
        {
            return Ok(await mediator.Send(query));
        }

        // Dashboard: totals, every loan's figures and the selected month's dues across loans.
        [HttpGet("overview")]
        public async Task<IActionResult> GetOverview([FromQuery] GetLoanOverviewQuery query)
        {
            return Ok(await mediator.Send(query));
        }

        // Details page: summary, monthly breakdown, payments and advance deductions.
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById([FromRoute]Guid id)
        {
            return Ok(await mediator.Send(new GetByIdLoanQuery(id)));
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateLoanCommand command)
        {
            var id = await mediator.Send(command);
            return CreatedAtAction(nameof(GetById), new { id }, null);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update([FromRoute]Guid id, UpdateLoanCommand command)
        {
            command.LoanId = id;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpPatch("toggle/{id}")]
        public async Task<IActionResult> Toggle([FromRoute]Guid id, ToggleLoanCommand command)
        {
            command.LoanId = id;
            await mediator.Send(command);
            return NoContent();
        }

        // Uses the advance balance on due months that are still short; returns how many deductions were made.
        [HttpPost("{id}/apply-advance")]
        public async Task<IActionResult> ApplyAdvance([FromRoute]Guid id)
        {
            return Ok(await mediator.Send(new ApplyLoanAdvanceCommand(id)));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete([FromRoute]Guid id)
        {
            await mediator.Send(new ToggleLoanCommand { LoanId = id, IsActive = false });
            return NoContent();
        }
    }
}
