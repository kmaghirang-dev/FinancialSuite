using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Create;
using FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Delete;
using FinancialSuite.Application.CreditCardInstallmentPlan.Commands.Update;
using FinancialSuite.Application.CreditCardInstallmentPlan.Queries.GetAll;
using FinancialSuite.Application.CreditCardInstallmentPlan.Queries.GetById;

namespace FinancialSuite.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/credit-card-installment-plans")]
    public class CreditCardInstallmentPlanController(IMediator mediator) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] GetAllCreditCardInstallmentPlanQuery query)
        {
            return Ok(await mediator.Send(query));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById([FromRoute]Guid id)
        {
            return Ok(await mediator.Send(new GetByIdCreditCardInstallmentPlanQuery(id)));
        }

        [HttpPost]
        public async Task<IActionResult> Create(CreateCreditCardInstallmentPlanCommand command)
        {
            var id = await mediator.Send(command);
            return CreatedAtAction(nameof(GetById), new { id }, null);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update([FromRoute]Guid id, UpdateCreditCardInstallmentPlanCommand command)
        {
            command.CreditCardInstallmentPlanId = id;
            await mediator.Send(command);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete([FromRoute]Guid id)
        {
            await mediator.Send(new DeleteCreditCardInstallmentPlanCommand(id));
            return NoContent();
        }
    }
}
