using System.ComponentModel.DataAnnotations;

namespace SISMS.Api.DTOs;

public record LoginRequest(
    [Required] string Username,
    [Required] string Password
);

public record LoginResponse(string Token, UserInfo User);
public record UserInfo(int Id, string Username, string Role);
