using Microsoft.AspNetCore.Mvc;
using Models;

namespace Services
{
    public class ControllerBaseService : ControllerBase
    {
        protected ActionResult SendResponse<T>(Response<T> response)
        {
            if (!response.Success)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }
    }
}
