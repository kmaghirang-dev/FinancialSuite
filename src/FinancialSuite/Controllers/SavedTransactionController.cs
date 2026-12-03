using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialSuite.Application.SavedTransaction.Commands.Create;
using FinancialSuite.Application.SavedTransaction.Commands.Delete;
using FinancialSuite.Application.SavedTransaction.Commands.Toggle;
using FinancialSuite.Application.SavedTransaction.Commands.Update;
using FinancialSuite.Application.SavedTransaction.Queries;
using FinancialSuite.Application.SavedTransaction.Queries.GetPending;

namespace FinancialSuite.API.Controllers
{
    // Reusable Money In / Money Out templates that fill the transaction form.
    [ApiController]
    [Authorize]
    [Route("api/saved-transactions")]
    public class SavedTransactionController(IMediator mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] GetAllSavedTransactionQuery query)
        {
            return Ok(await mediator.Send(query));
        }

        // Saved transactions with a due day not recorded yet in the month.
        [HttpGet("pending")]
        public async Task<IActionResult> GetPending([FromQuery] GetPendingSavedTransactionQuery query)
        {
            return Ok(await mediator.Send(query));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById([FromRoute] Guid id)
        {
            return Ok(await mediator.Send(new GetByIdSavedTransactionQuery(id)));
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateSavedTransactionCommand command)
        {
            var id = await mediator.Send(command);
            return CreatedAtAction(nameof(GetById), new { id }, null);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update([FromRoute] Guid id, UpdateSavedTransactionCommand command)
        {
            command.SavedTransactionId = id;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpPatch("toggle/{id}")]
        public async Task<IActionResult> Toggle([FromRoute] Guid id, ToggleSavedTransactionCommand command)
        {
            command.SavedTransactionId = id;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete([FromRoute] Guid id)
        {
            await mediator.Send(new DeleteSavedTransactionCommand(id));
            return NoContent();
        }
    }
}
