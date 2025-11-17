using System;

namespace UserService.Application.DTOs;

public record TokenDto(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    string TokenType = "Bearer");
