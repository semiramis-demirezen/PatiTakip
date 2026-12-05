using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PatiTakip.Dtos;
using PatiTakip.Services;

namespace PatiTakip.Controllers.Api;

// API ve MCP istemcileri icin token uretir
[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    public AuthApiController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // POST api/auth/token  -> { "email": "...", "password": "..." }
    [HttpPost("token")]
    [AllowAnonymous]
    public async Task<IActionResult> Token([FromBody] TokenRequestDto request)
    {
        IdentityUser? user = await _userManager.FindByEmailAsync(request.Email);

        // kullanici yoksa veya sifre hataliysa 401 donuyoruz
        if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            return Unauthorized(new { message = "E-posta veya şifre hatalı." });
        }

        // kullanicinin kimlik ve rol bilgilerini token'a koyuyoruz
        var principal = await _signInManager.CreateUserPrincipalAsync(user);

        return SignIn(principal, AuthSchemes.Bearer);
    }
}
