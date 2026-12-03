using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialSuite.Application.LedgerCategory;

namespace FinancialSuite.API.Controllers
{
    // The Money In / Money Out category tree (categories and subcategories to any depth).
    [ApiController]
    [Authorize]
    [Route("api/ledger-categories")]
    public class LedgerCategoryController(IMediator mediator) : ControllerBase
    {
        // Every category, active or not, with how many rows use it.
        [HttpGet]
        public async Task<IActionResult> GetTree()
        {
            return Ok(await mediator.Send(new GetLedgerCategoryTreeQuery()));
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateLedgerCategoryCommand command)
        {
            var id = await mediator.Send(command);
            return Created(string.Empty, new { id });
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update([FromRoute] Guid id, UpdateLedgerCategoryCommand command)
        {
            command.Id = id;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpPatch("toggle/{id}")]
        public async Task<IActionResult> Toggle([FromRoute] Guid id, ToggleLedgerCategoryCommand command)
        {
            command.Id = id;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete([FromRoute] Guid id)
        {
            await mediator.Send(new DeleteLedgerCategoryCommand(id));
            return NoContent();
        }
    }
}
