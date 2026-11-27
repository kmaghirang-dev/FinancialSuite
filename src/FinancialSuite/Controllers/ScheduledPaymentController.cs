using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialSuite.Application.ScheduledPayment.Commands.Create;
using FinancialSuite.Application.ScheduledPayment.Commands.SetEnabled;
using FinancialSuite.Application.ScheduledPayment.Commands.Toggle;
using FinancialSuite.Application.ScheduledPayment.Commands.Update;
using FinancialSuite.Application.ScheduledPayment.Queries.GetAll;
using FinancialSuite.Application.ScheduledPayment.Queries.GetById;
using FinancialSuite.Application.ScheduledPayment.Queries.GetOverview;

namespace FinancialSuite.API.Controllers
{
    // Recurring payments and installment plans; both generate ledger transactions on their billing dates.
    [ApiController]
    [Authorize]
    [Route("api/scheduled-payments")]
    public class ScheduledPaymentController(IMediator mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] GetAllScheduledPaymentQuery query)
        {
            return Ok(await mediator.Send(query));
        }

        // Recurring commitments, installment progress and what will be generated in the next few days.
        [HttpGet("overview")]
        public async Task<IActionResult> GetOverview([FromQuery] GetScheduledPaymentOverviewQuery query)
        {
            return Ok(await mediator.Send(query));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById([FromRoute]Guid id)
        {
            return Ok(await mediator.Send(new GetByIdScheduledPaymentQuery(id)));
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateScheduledPaymentCommand command)
        {
            var id = await mediator.Send(command);
            return CreatedAtAction(nameof(GetById), new { id }, null);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update([FromRoute]Guid id, UpdateScheduledPaymentCommand command)
        {
            command.ScheduledPaymentId = id;
            await mediator.Send(command);
            return NoContent();
        }

        // Recurring ON/OFF.
        [HttpPatch("{id}/enabled")]
        public async Task<IActionResult> SetEnabled([FromRoute]Guid id, SetScheduledPaymentEnabledCommand command)
        {
            command.ScheduledPaymentId = id;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpPatch("toggle/{id}")]
        public async Task<IActionResult> Toggle([FromRoute]Guid id, ToggleScheduledPaymentCommand command)
        {
            command.ScheduledPaymentId = id;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete([FromRoute]Guid id)
        {
            await mediator.Send(new ToggleScheduledPaymentCommand { ScheduledPaymentId = id, IsActive = false });
            return NoContent();
        }
    }
}
