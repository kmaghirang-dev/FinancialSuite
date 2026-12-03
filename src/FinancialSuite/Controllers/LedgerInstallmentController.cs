using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialSuite.Application.LedgerInstallment.Commands;
using FinancialSuite.Application.LedgerInstallment.Queries;

namespace FinancialSuite.API.Controllers
{
    // Amounts paid or received over a number of months; each month is a ledger row kept in step with its installment.
    [ApiController]
    [Authorize]
    [Route("api/ledger-installments")]
    public class LedgerInstallmentController(IMediator mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] GetAllLedgerInstallmentQuery query)
        {
            return Ok(await mediator.Send(query));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById([FromRoute] Guid id)
        {
            return Ok(await mediator.Send(new GetByIdLedgerInstallmentQuery(id)));
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateLedgerInstallmentCommand command)
        {
            var id = await mediator.Send(command);
            return CreatedAtAction(nameof(GetById), new { id }, null);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update([FromRoute] Guid id, UpdateLedgerInstallmentCommand command)
        {
            command.LedgerInstallmentId = id;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpPatch("{id}/months/{number}")]
        public async Task<IActionResult> UpdateMonth([FromRoute] Guid id, [FromRoute] int number, UpdateLedgerInstallmentMonthCommand command)
        {
            command.LedgerInstallmentId = id;
            command.InstallmentNumber = number;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete([FromRoute] Guid id)
        {
            await mediator.Send(new DeleteLedgerInstallmentCommand(id));
            return NoContent();
        }
    }
}
