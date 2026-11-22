using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using MusicStore.Application.Common.Exceptions;

namespace MusicStore.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected int CurrentUserId
    {
        get
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                      ?? User.FindFirstValue("sub");

            if (int.TryParse(raw, out var id)) return id;
            throw AppException.Unauthorized("Sesión inválida. Inicia sesión de nuevo");
        }
    }
}
