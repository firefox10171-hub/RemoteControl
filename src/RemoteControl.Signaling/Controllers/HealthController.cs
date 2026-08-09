using Microsoft.AspNetCore.Mvc;

namespace RemoteControl.Signaling.Controllers;

[ApiController]
[Route("[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            Status = "Online",
            Service = "RemoteControl.Signaling",
            Timestamp = DateTime.UtcNow
        });
    }
}
