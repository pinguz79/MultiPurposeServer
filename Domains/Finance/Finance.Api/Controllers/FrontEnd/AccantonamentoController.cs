using Finance.Api.Application;
using Finance.Contracts.Responses;
using Finance.DataModel.Models;

using Microsoft.AspNetCore.Mvc;

namespace Finance.Api.Controllers.FrontEnd
{
    [Route("Finance/FrontEnd/Conto/{contoId:guid}/Accantonamento")]
    [ApiController]
    public class AccantonamentoController(IAccantonamentoService service) : FinanceFrontEndControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> Get(Guid contoId, [FromQuery] DateOnly? date = null)
        {
            try
            {
                DateOnly referenceDate = date ?? DateOnly.FromDateTime(DateTime.Today);
                AccantonamentoIndicators indicators = await service.GetIndicators(contoId, referenceDate);
                return Ok(new AccantonamentoIndicatorsDto(referenceDate, indicators.ActualBalance, indicators.ExpectedBalance));
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (ArgumentException exception)
            {
                return BadRequest(new ProblemDetails { Title = "Data di accantonamento non valida", Detail = exception.Message });
            }
            catch (FormulaEvaluationException exception)
            {
                return UnprocessableEntity(new FormulaEvaluationErrorDto(exception));
            }
        }
    }
}
