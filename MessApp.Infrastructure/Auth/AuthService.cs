using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MessApp.Application.Auth;
using MessApp.Domain.Entities;
using MessApp.Domain.Enums;
using MessApp.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MessApp.Infrastructure.Auth;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly JwtSettings _jwt;

    public AuthService(AppDbContext db, IOptions<JwtSettings> jwt)
    {
        _db = db;
        _jwt = jwt.Value;
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request)
    {
        var user = await _db.Users.Include(u => u.Member)
            .FirstOrDefaultAsync(u => u.Phone == request.Phone && u.IsActive);

        // Same result for wrong phone or wrong password (security)
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return null;

        var expires = DateTime.UtcNow.AddMinutes(_jwt.ExpiryMinutes);
        var name = user.Member?.Name ?? user.Phone;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, name),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("memberId", user.MemberId?.ToString() ?? "")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: creds);

        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token),
            expires, user.Role.ToString(), name);
    }

    public async Task<(bool Success, string? Error)> RegisterAsync(RegisterRequest request)
    {
        if (await _db.Users.AnyAsync(u => u.Phone == request.Phone))
            return (false, "This phone number is already registered.");

        if (request.Password.Length < 6)
            return (false, "Password must be at least 6 characters.");

        var member = new Member
        {
            Name = request.MemberName,
            Phone = request.Phone,
            JoinDate = DateOnly.FromDateTime(DateTime.Today),
            IsActive = true
        };

        var user = new User
        {
            Phone = request.Phone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = request.IsManager ? UserRole.Manager : UserRole.Member,
            Member = member
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ChangePasswordAsync(int userId, ChangePasswordRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsActive);
        if (user is null) return (false, "User account was not found.");
        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            return (false, "Current password is incorrect.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await _db.SaveChangesAsync();
        return (true, null);
    }
}
