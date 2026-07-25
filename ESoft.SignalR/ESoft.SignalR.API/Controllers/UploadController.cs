using ESoft.SignalR.API.Contracts.V1;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Esoft.Core.Security;

namespace ESoft.SignalR.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/v1/uploads")]
    public class UploadController : ControllerBase
    {
        private readonly ILogger<UploadController> _logger;

        public UploadController(ILogger<UploadController> logger)
        {
            _logger = logger;
        }

        [Authorize(Policy = EsoftPolicies.UploadsRead)]
        [HttpGet]
        public ActionResult<UploadStatusResponse> UploadStatus()
        {
            return Ok(new UploadStatusResponse("Ready"));
        }

        [Authorize(Policy = EsoftPolicies.UploadsCreate)]
        [HttpPost]
        public IActionResult Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("No file found");
            }

            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", file.FileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                file.CopyTo(stream);
            }

            _logger.LogInformation("Uploaded file {FileName} with {Length} bytes.", file.FileName, file.Length);
            return Ok(new UploadResponse(file.FileName, file.Length, "Uploaded"));
        }

    }
}
