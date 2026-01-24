using Microsoft.AspNetCore.Mvc;
using AuthServer.Infrastructure;
using AuthServer.Models;
using AuthServer.Services;

namespace AuthServer.Controllers
{
    [ApiController]
    [Route("")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ITokenService _tokenService;
        
        public AuthController(IAuthService authService, ITokenService tokenService)
        {
            _authService = authService;
            _tokenService = tokenService;
        }
        
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] AuthRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Username) || 
                string.IsNullOrWhiteSpace(request?.Password))
                return BadRequest("Invalid request");
            
            var result = await _authService.RegisterAsync(request.Username, request.Password);
            
            return result switch
            {
                AuthResult.Success success => Ok(new { UserId = success.UserId }),
                AuthResult.UsernameExists => Conflict("Username already exists"),
                AuthResult.Error error => StatusCode(500, error.Message),
                _ => StatusCode(500)
            };
        }
        
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] AuthRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Username) || 
                string.IsNullOrWhiteSpace(request?.Password))
                return BadRequest("Invalid request");
            
            var result = await _authService.LoginAsync(request.Username, request.Password);
            
            return result switch
            {
                AuthResult.Success success => 
                    Ok(new LoginResponse(_tokenService.GenerateToken(success.UserId))),
                AuthResult.InvalidCredentials => Unauthorized(),
                AuthResult.Error error => StatusCode(500, error.Message),
                _ => StatusCode(500)
            };
        }
        
        [HttpGet("validate")]
        public async Task<IActionResult> Validate([FromHeader(Name = "X-Token")] string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return Ok(new { Valid = false });
            
            var validationResult = await _tokenService.ValidateTokenAsync(token);
            
            if (validationResult == null)
                return Ok(new { Valid = false });
            
            return Ok(new { Valid = true, UserId = validationResult.Value.UserId });
        }
    }
}