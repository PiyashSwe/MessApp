namespace MessApp.Application.Auth;

public record LoginRequest(string Phone, string Password);

// Only a Manager can create new accounts
public record RegisterRequest(string Phone, string Password, string MemberName, bool IsManager);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public record AuthResponse(string Token, DateTime ExpiresAt, string Role, string Name);
