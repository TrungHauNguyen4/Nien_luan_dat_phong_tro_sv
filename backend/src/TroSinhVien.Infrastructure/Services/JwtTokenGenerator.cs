using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Entities;

namespace TroSinhVien.Infrastructure.Services;

public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly IConfiguration _configuration;

    public JwtTokenGenerator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string GenerateToken(NguoiDung nguoiDung)
    {
        var secretKey = _configuration["JwtSettings:SecretKey"] 
            ?? "TroSinhVien_CleanArchitecture_SecretKey_2026_Secure_JWT_Key!";
        var issuer = _configuration["JwtSettings:Issuer"] ?? "TroSinhVienApi";
        var audience = _configuration["JwtSettings:Audience"] ?? "TroSinhVienClient";
        var expiryMinutes = double.TryParse(_configuration["JwtSettings:ExpiryMinutes"], out var exp) ? exp : 1440;

        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(secretKey);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, nguoiDung.Id),
            new(ClaimTypes.Email, nguoiDung.Email),
            new(ClaimTypes.Name, nguoiDung.HoTen),
            new(ClaimTypes.Role, nguoiDung.VaiTro.ToString()),
            new("trangThaiTaiKhoan", nguoiDung.TrangThaiTaiKhoan.ToString())
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(expiryMinutes),
            Issuer = issuer,
            Audience = audience,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
