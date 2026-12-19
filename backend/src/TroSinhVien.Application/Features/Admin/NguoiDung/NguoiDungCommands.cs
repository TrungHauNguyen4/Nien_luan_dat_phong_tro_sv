using MediatR;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Application.Common.Interfaces;
using TroSinhVien.Domain.Enums;
using TroSinhVien.Domain.Interfaces;
using NguoiDungEntity = TroSinhVien.Domain.Entities.NguoiDung;
using TinDangEntity = TroSinhVien.Domain.Entities.TinDang;

namespace TroSinhVien.Application.Features.Admin.NguoiDung;

public record TaoNguoiDungAdminCommand(TaoNguoiDungAdminDto Dto) : IRequest<TaoNguoiDungAdminResultDto>;

public class TaoNguoiDungAdminCommandHandler : IRequestHandler<TaoNguoiDungAdminCommand, TaoNguoiDungAdminResultDto>
{
    private readonly IRepository<NguoiDungEntity> _userRepo;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _uow;

    public TaoNguoiDungAdminCommandHandler(IRepository<NguoiDungEntity> userRepo, IPasswordHasher passwordHasher, IUnitOfWork uow)
    {
        _userRepo = userRepo;
        _passwordHasher = passwordHasher;
        _uow = uow;
    }

    public async Task<TaoNguoiDungAdminResultDto> Handle(TaoNguoiDungAdminCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;

        if (string.IsNullOrWhiteSpace(dto.HoTen) || string.IsNullOrWhiteSpace(dto.Email))
            throw new BadRequestException("Họ tên và email là bắt buộc.");

        var emailLower = dto.Email.Trim().ToLower();
        var emailExisted = await _userRepo.AnyAsync(new NguoiDungEmailSpec(emailLower), cancellationToken);
        if (emailExisted)
            throw new BadRequestException($"Email '{dto.Email}' đã được đăng ký trong hệ thống.");

        if (!Enum.IsDefined(typeof(VaiTroNguoiDung), dto.VaiTro))
            throw new BadRequestException("Vai trò người dùng không hợp lệ.");

        var rawPassword = string.IsNullOrWhiteSpace(dto.MatKhau)
            ? Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(12))
            : dto.MatKhau;
        var passwordHash = _passwordHasher.HashPassword(rawPassword);
        var userId = "U" + Guid.NewGuid().ToString("N")[..8].ToUpper();
        while (await _userRepo.GetByIdAsync(userId, cancellationToken) != null)
        {
            userId = "U" + Guid.NewGuid().ToString("N")[..8].ToUpper();
        }

        var user = new NguoiDungEntity
        {
            Id = userId,
            HoTen = dto.HoTen.Trim(),
            Email = emailLower,
            SoDienThoai = dto.SoDienThoai?.Trim(),
            MatKhauHash = passwordHash,
            VaiTro = dto.VaiTro,
            TrangThaiHoatDong = true,
            TrangThaiTaiKhoan = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _userRepo.AddAsync(user, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return new TaoNguoiDungAdminResultDto(
            "Tạo tài khoản người dùng mới thành công!",
            user.Id
        );
    }
}

public record DoiTrangThaiTaiKhoanAdminCommand(string Id, DoiTrangThaiTaiKhoanDto Dto) : IRequest<DoiTrangThaiTaiKhoanResultDto>;

public class DoiTrangThaiTaiKhoanAdminCommandHandler : IRequestHandler<DoiTrangThaiTaiKhoanAdminCommand, DoiTrangThaiTaiKhoanResultDto>
{
    private readonly IRepository<NguoiDungEntity> _userRepo;
    private readonly IUnitOfWork _uow;

    public DoiTrangThaiTaiKhoanAdminCommandHandler(IRepository<NguoiDungEntity> userRepo, IUnitOfWork uow)
    {
        _userRepo = userRepo;
        _uow = uow;
    }

    public async Task<DoiTrangThaiTaiKhoanResultDto> Handle(DoiTrangThaiTaiKhoanAdminCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepo.FirstOrDefaultAsync(new NguoiDungAdminTrackingSpec(request.Id), cancellationToken);
        if (user == null)
            throw new NotFoundException("Không tìm thấy người dùng.");

        user.TrangThaiTaiKhoan = request.Dto.TrangThaiTaiKhoan;
        user.TrangThaiHoatDong = (request.Dto.TrangThaiTaiKhoan == 1);
        user.UpdatedAt = DateTime.UtcNow;

        _userRepo.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        string actionText = request.Dto.TrangThaiTaiKhoan == 1 ? "Mở khóa tài khoản" : "Khóa tài khoản";
        return new DoiTrangThaiTaiKhoanResultDto(
            $"{actionText} thành công cho người dùng {user.HoTen}!",
            user.TrangThaiTaiKhoan
        );
    }
}

public record CapNhatNguoiDungAdminCommand(string Id, SuaNguoiDungAdminDto Dto) : IRequest<CapNhatNguoiDungAdminResultDto>;

public class CapNhatNguoiDungAdminCommandHandler : IRequestHandler<CapNhatNguoiDungAdminCommand, CapNhatNguoiDungAdminResultDto>
{
    private readonly IRepository<NguoiDungEntity> _userRepo;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _uow;

    public CapNhatNguoiDungAdminCommandHandler(IRepository<NguoiDungEntity> userRepo, IPasswordHasher passwordHasher, IUnitOfWork uow)
    {
        _userRepo = userRepo;
        _passwordHasher = passwordHasher;
        _uow = uow;
    }

    public async Task<CapNhatNguoiDungAdminResultDto> Handle(CapNhatNguoiDungAdminCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepo.FirstOrDefaultAsync(new NguoiDungAdminTrackingSpec(request.Id), cancellationToken);
        if (user == null)
            throw new NotFoundException("Không tìm thấy người dùng.");

        var dto = request.Dto;
        if (string.IsNullOrWhiteSpace(dto.HoTen) || string.IsNullOrWhiteSpace(dto.Email))
            throw new BadRequestException("Họ tên và email không được để trống.");

        var emailLower = dto.Email.Trim().ToLower();
        var emailExisted = await _userRepo.AnyAsync(new NguoiDungEmailExcludeSpec(request.Id, emailLower), cancellationToken);
        if (emailExisted)
            throw new BadRequestException($"Email '{dto.Email}' đã được sử dụng bởi tài khoản khác.");

        user.HoTen = dto.HoTen.Trim();
        user.Email = emailLower;
        user.SoDienThoai = dto.SoDienThoai?.Trim();
        if (dto.VaiTro.HasValue) user.VaiTro = dto.VaiTro.Value;
        if (dto.TrangThaiTaiKhoan.HasValue)
        {
            user.TrangThaiTaiKhoan = dto.TrangThaiTaiKhoan.Value;
            user.TrangThaiHoatDong = (dto.TrangThaiTaiKhoan.Value == 1);
        }
        if (!string.IsNullOrWhiteSpace(dto.MatKhauMoi))
        {
            user.MatKhauHash = _passwordHasher.HashPassword(dto.MatKhauMoi);
        }

        var words = user.HoTen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        user.TenVietTat = words.Length switch
        {
            0 => "ND",
            1 => words[0].Substring(0, Math.Min(2, words[0].Length)).ToUpper(),
            _ => (words[0][0].ToString() + words[^1][0].ToString()).ToUpper()
        };

        user.UpdatedAt = DateTime.UtcNow;
        _userRepo.Update(user);
        await _uow.SaveChangesAsync(cancellationToken);

        var data = new
        {
            user.Id,
            user.HoTen,
            user.Email,
            user.SoDienThoai,
            VaiTro = user.VaiTro.ToString(),
            user.TrangThaiTaiKhoan,
            user.TrangThaiHoatDong
        };

        return new CapNhatNguoiDungAdminResultDto(
            $"Đã cập nhật thông tin người dùng {user.HoTen} thành công!",
            data
        );
    }
}

public record XoaNguoiDungAdminCommand(string Id) : IRequest<string>;

public class XoaNguoiDungAdminCommandHandler : IRequestHandler<XoaNguoiDungAdminCommand, string>
{
    private readonly IRepository<NguoiDungEntity> _userRepo;
    private readonly IRepository<TinDangEntity> _tinDangRepo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public XoaNguoiDungAdminCommandHandler(
        IRepository<NguoiDungEntity> userRepo,
        IRepository<TinDangEntity> tinDangRepo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _userRepo = userRepo;
        _tinDangRepo = tinDangRepo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<string> Handle(XoaNguoiDungAdminCommand request, CancellationToken cancellationToken)
    {
        var adminId = AdminCommon.LayAdminId(_currentUser);
        if (adminId == request.Id)
            throw new BadRequestException("Không thể tự xóa tài khoản quản trị đang đăng nhập.");

        var user = await _userRepo.FirstOrDefaultAsync(new NguoiDungAdminTrackingSpec(request.Id), cancellationToken);
        if (user == null)
            throw new NotFoundException("Không tìm thấy người dùng cần xóa.");

        user.IsDeleted = true;
        user.TrangThaiHoatDong = false;
        user.TrangThaiTaiKhoan = 3;
        user.UpdatedAt = DateTime.UtcNow;
        _userRepo.Update(user);

        var phongIds = user.DanhSachPhongTro?.Select(p => p.Id).ToList() ?? new List<string>();
        if (phongIds.Count > 0)
        {
            var activeListings = await _tinDangRepo.FindAsync(t => phongIds.Contains(t.PhongTroId) && !t.IsDeleted, cancellationToken);
            foreach (var tin in activeListings)
            {
                tin.TrangThai = TrangThaiTinDang.TuChoi;
                tin.LyDoTuChoi = "Tài khoản chủ trọ đã bị gỡ khỏi hệ thống.";
                tin.UpdatedAt = DateTime.UtcNow;
                _tinDangRepo.Update(tin);
            }
        }

        await _uow.SaveChangesAsync(cancellationToken);

        return $"Đã xóa tài khoản {user.HoTen} khỏi hệ thống thành công!";
    }
}

internal sealed class NguoiDungEmailSpec : TroSinhVien.Domain.Specifications.BaseSpecification<NguoiDungEntity>
{
    public NguoiDungEmailSpec(string emailLower)
    {
        Where(u => u.Email.ToLower() == emailLower);
    }
}

internal sealed class NguoiDungEmailExcludeSpec : TroSinhVien.Domain.Specifications.BaseSpecification<NguoiDungEntity>
{
    public NguoiDungEmailExcludeSpec(string excludeId, string emailLower)
    {
        Where(u => u.Id != excludeId && u.Email.ToLower() == emailLower);
    }
}
