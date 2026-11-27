using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialSuite.Application.LedgerTransaction.Commands.Create;
using FinancialSuite.Application.LedgerTransaction.Commands.Delete;
using FinancialSuite.Application.LedgerTransaction.Commands.Update;
using FinancialSuite.Application.LedgerTransaction.Queries.GetAllPaginated;
using FinancialSuite.Application.LedgerTransaction.Queries.GetById;
using FinancialSuite.Application.LedgerTransaction.Queries.GetOptions;
using FinancialSuite.Application.LedgerTransaction.Queries.GetReport;

namespace FinancialSuite.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/ledger-transactions")]
    public class LedgerTransactionController(IMediator mediator) : ControllerBase
    {
        [HttpGet("paginated")]
        public async Task<IActionResult> GetAllPaginated([FromQuery] GetAllPaginatedLedgerTransactionQuery query)
        {
            return Ok(await mediator.Send(query));
        }

        // Money in vs out, month by month, and breakdowns by category, detail and payment method.
        [HttpGet("report")]
        public async Task<IActionResult> GetReport([FromQuery] GetLedgerReportQuery query)
        {
            return Ok(await mediator.Send(query));
        }

        // Payment methods and income/expense categories with their details, for the ledger forms.
        [HttpGet("options")]
        public async Task<IActionResult> GetOptions()
        {
            return Ok(await mediator.Send(new GetLedgerOptionsQuery()));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById([FromRoute]Guid id)
        {
            return Ok(await mediator.Send(new GetByIdLedgerTransactionQuery(id)));
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateLedgerTransactionCommand command)
        {
            var id = await mediator.Send(command);
            return CreatedAtAction(nameof(GetById), new { id }, null);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update([FromRoute]Guid id, UpdateLedgerTransactionCommand command)
        {
            command.LedgerTransactionId = id;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete([FromRoute]Guid id)
        {
            await mediator.Send(new DeleteLedgerTransactionCommand(id));
            return NoContent();
        }
    }
}
