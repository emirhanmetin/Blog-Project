using Blog.Application.DTOs;
using Blog.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Blog.WebUI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            ILogger<AuthController> logger)
        {
            _userManager = userManager;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost("login")]
        public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(new LoginResponse { Success = false, Message = "Invalid request" });

                var user = await _userManager.FindByEmailAsync(request.Email);
                if (user is null)
                    return Unauthorized(new LoginResponse { Success = false, Message = "Invalid email or password" });

                var result = await _userManager.CheckPasswordAsync(user, request.Password);

                if (!result)
                {
                    return Unauthorized(new LoginResponse { Success = false, Message = "Invalid email or password" });
                }

                var (token, expiresAtUtc) = await GenerateJwtTokenAsync(user);

                _logger.LogInformation("User {UserId} logged in successfully", user.Id);

                return Ok(new LoginResponse
                {
                    Success = true,
                    Message = "Login successful",
                    Token = token,
                    ExpiresAtUtc = expiresAtUtc,
                    User = new UserInfo
                    {
                        Id = user.Id,
                        Email = user.Email!,
                        UserName = user.UserName
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login");
                return StatusCode(500, new LoginResponse { Success = false, Message = "An error occurred during login" });
            }
        }

        [HttpPost("register")]
        public async Task<ActionResult<RegisterResponse>> Register([FromBody] RegisterRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(new RegisterResponse { Success = false, Message = "Invalid request" });

                if (request.Password != request.ConfirmPassword)
                    return BadRequest(new RegisterResponse { Success = false, Message = "Passwords do not match" });

                var user = new ApplicationUser(
                    request.FirstName,
                    request.LastName,
                    request.Email);

                var result = await _userManager.CreateAsync(user, request.Password);

                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    return BadRequest(new RegisterResponse { Success = false, Message = errors });
                }

                await _userManager.AddToRoleAsync(user, Roles.Member);

                _logger.LogInformation("User {UserId} registered successfully", user.Id);

                return CreatedAtAction(nameof(Register), new RegisterResponse
                {
                    Success = true,
                    Message = "Registration successful. Please login."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during registration");
                return StatusCode(500, new RegisterResponse { Success = false, Message = "An error occurred during registration" });
            }
        }

        private async Task<(string Token, DateTime ExpiresAtUtc)> GenerateJwtTokenAsync(ApplicationUser user)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secretKey = jwtSettings["SecretKey"]!;
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Email, user.Email!),
                new Claim(ClaimTypes.Name, user.UserName!)
            };

            var roles = await _userManager.GetRolesAsync(user);
            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            var expirationMinutes = jwtSettings.GetValue<int?>("ExpirationMinutes") ?? 60;
            var expiresAtUtc = DateTime.UtcNow.AddMinutes(expirationMinutes);

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: expiresAtUtc,
                signingCredentials: credentials
            );

            return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
        }
    }
}
