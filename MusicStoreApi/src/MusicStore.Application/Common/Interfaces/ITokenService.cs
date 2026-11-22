using MusicStore.Domain.Entities;

namespace MusicStore.Application.Common.Interfaces;

public interface ITokenService
{
    int AccessTokenMinutes { get; }
    string CreateAccessToken(Usuario usuario);
    string CreateRefreshToken();
}
