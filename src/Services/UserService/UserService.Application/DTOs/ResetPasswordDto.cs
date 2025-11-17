namespace UserService.Application.DTOs;

public record ResetPasswordDto(
    string Email,
    string ResetToken,
    string NewPassword);
