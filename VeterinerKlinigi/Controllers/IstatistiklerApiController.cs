using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Dtolar;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Servisler;

[ApiController]
[Route("api/istatistikler")]
[Authorize(Roles = Roller.Admin)]
public class IstatistiklerApiController : ControllerBase
{
    private readonly IstatistikServisi _istatistikServisi;

    public IstatistiklerApiController(IstatistikServisi istatistikServisi)
    {
        _istatistikServisi = istatistikServisi;
    }

    
    [HttpGet("hizmete-gore")]
    public async Task<ActionResult<List<HizmetIstatistikDto>>> HizmeteGore()
    {
        return Ok(await _istatistikServisi.HizmeteGoreAsync());
    }
}