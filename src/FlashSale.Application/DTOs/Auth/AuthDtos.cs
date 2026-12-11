using System.ComponentModel.DataAnnotations;
using FlashSale.Domain.Enums;

namespace FlashSale.Application.DTOs.Auth;

public record RegisterRequest(
    [Required] string FullName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    UserRole Role = UserRole.Customer
);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record AuthResponse(
    Guid UserId,
    string FullName,
    string Email,
    string Role,
    string AccessToken
);
