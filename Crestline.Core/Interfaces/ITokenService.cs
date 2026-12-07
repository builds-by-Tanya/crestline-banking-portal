using Crestline.Core.Entities;

namespace Crestline.Core.Interfaces;

public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateToken(User user);
}
