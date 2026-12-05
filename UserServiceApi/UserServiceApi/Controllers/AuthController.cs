using Microsoft.AspNetCore.Mvc;
using UserApiClassLibrary.Auth.Entities.Dtos;
using UserApiClassLibrary.Auth.Services;
using UserApiClassLibrary.User.Entities.Results;

namespace UserServiceApi.Controllers
{
    /// <summary>
    /// Fica sob /api/user/auth para passar pela mesma location /user/ do gateway nginx.
    /// </summary>
    [ApiController]
    [Route("api/user/auth")]
    public class AuthController(
        IGoogleAuthService googleAuthService
        ) : ControllerBase
    {
        [HttpPost("google")]
        public async Task<ActionResult<UserResult>> Google([FromBody] GoogleLoginDto dto)
        {
            try
            {
                return Ok(await googleAuthService.SignInAsync(dto));
            }
            catch (GoogleAuthInvalidTokenException ex)
            {
                return Problem(ex.Message, statusCode: StatusCodes.Status401Unauthorized);
            }
            catch (GoogleAuthNotConfiguredException ex)
            {
                return Problem(ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }
    }
}
