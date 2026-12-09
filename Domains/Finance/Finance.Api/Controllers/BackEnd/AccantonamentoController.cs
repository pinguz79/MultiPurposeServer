using Finance.Api.Application;
using Finance.Contracts.Requests;
using Finance.Contracts.Responses;

using Microsoft.AspNetCore.Mvc;

namespace Finance.Api.Controllers.BackEnd
{
    [Route("Finance/BackEnd/Conto/{contoId:guid}/Accantonamento")]
    [ApiController]
    public class AccantonamentoController(IAccantonamentoService service) : FinanceBackEndControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> Get(Guid contoId)
        {
            try
            {
                return Ok(new AccantonamentoDto(await service.Get(contoId)));
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        [HttpPut]
        public async Task<IActionResult> Save(Guid contoId, [FromBody] SaveAccantonamentoRequest request)
        {
            try
            {
                if (request.Quotas is null || request.Quotas.Any(item => item is null))
                {
                    throw new ArgumentException("Specificare le quote di accantonamento.");
                }
                var configuration = new AccantonamentoConfiguration(request.SnapshotDate, request.InitialBalance, request.InitialExpected,
                    request.DayOfMonth, [.. request.Quotas.Select(item => new QuotaAccantonamento(item.ValidFrom, item.Amount))]);
                return Ok(new AccantonamentoDto(await service.Save(contoId, configuration)));
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (ArgumentException exception)
            {
                return BadRequest(new ProblemDetails { Title = "Accantonamento non valido", Detail = exception.Message });
            }
        }
    }
}
