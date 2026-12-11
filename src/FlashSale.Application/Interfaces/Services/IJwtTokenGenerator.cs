using FlashSale.Domain.Entities;

namespace FlashSale.Application.Interfaces.Services;

public interface IJwtTokenGenerator
{
    string GenerateToken(User user);
}
