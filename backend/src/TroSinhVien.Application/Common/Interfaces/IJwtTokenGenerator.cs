using TroSinhVien.Domain.Entities;

namespace TroSinhVien.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateToken(NguoiDung nguoiDung);
}
