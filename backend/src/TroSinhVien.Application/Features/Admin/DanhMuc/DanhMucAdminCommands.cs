using MediatR;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using TroSinhVien.Application.Common.DTOs;
using TroSinhVien.Application.Common.Exceptions;
using TroSinhVien.Domain.Entities;
using TroSinhVien.Domain.Interfaces;

namespace TroSinhVien.Application.Features.Admin.DanhMuc;

// --- KHU VỰC COMMANDS ---

public record TaoKhuVucCommand(KhuVucCrudDto Dto) : IRequest<KhuVucAdminDto>;

public class TaoKhuVucCommandHandler : IRequestHandler<TaoKhuVucCommand, KhuVucAdminDto>
{
    private readonly IRepository<KhuVuc> _khuVucRepo;
    private readonly IUnitOfWork _uow;

    public TaoKhuVucCommandHandler(IRepository<KhuVuc> khuVucRepo, IUnitOfWork uow)
    {
        _khuVucRepo = khuVucRepo;
        _uow = uow;
    }

    public async Task<KhuVucAdminDto> Handle(TaoKhuVucCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;
        if (string.IsNullOrWhiteSpace(dto.TenPhuong))
            throw new BadRequestException("Tên phường/xã là bắt buộc.");

        var id = string.IsNullOrWhiteSpace(dto.Id) ? "kv-" + Guid.NewGuid().ToString()[..6] : dto.Id.Trim();
        if (await _khuVucRepo.GetByIdAsync(id, cancellationToken) != null)
            throw new ConflictException($"Mã khu vực '{id}' đã tồn tại trong hệ thống.");

        var item = new KhuVuc
        {
            Id = id,
            TenPhuong = dto.TenPhuong.Trim(),
            QuanHuyen = string.IsNullOrWhiteSpace(dto.QuanHuyen) ? (dto.TinhThanh?.Trim() ?? string.Empty) : dto.QuanHuyen.Trim(),
            TinhThanh = string.IsNullOrWhiteSpace(dto.TinhThanh) ? "Cần Thơ" : dto.TinhThanh.Trim()
        };

        await _khuVucRepo.AddAsync(item, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return new KhuVucAdminDto(item.Id, item.TenPhuong, item.QuanHuyen, item.TinhThanh);
    }
}

public record CapNhatKhuVucCommand(string Id, KhuVucCrudDto Dto) : IRequest<KhuVucAdminDto>;

public class CapNhatKhuVucCommandHandler : IRequestHandler<CapNhatKhuVucCommand, KhuVucAdminDto>
{
    private readonly IRepository<KhuVuc> _khuVucRepo;
    private readonly IUnitOfWork _uow;

    public CapNhatKhuVucCommandHandler(IRepository<KhuVuc> khuVucRepo, IUnitOfWork uow)
    {
        _khuVucRepo = khuVucRepo;
        _uow = uow;
    }

    public async Task<KhuVucAdminDto> Handle(CapNhatKhuVucCommand request, CancellationToken cancellationToken)
    {
        var item = await _khuVucRepo.GetByIdAsync(request.Id, cancellationToken);
        if (item == null)
            throw new NotFoundException("Không tìm thấy khu vực.");

        var dto = request.Dto;
        if (!string.IsNullOrWhiteSpace(dto.TenPhuong)) item.TenPhuong = dto.TenPhuong.Trim();
        if (dto.QuanHuyen != null) item.QuanHuyen = dto.QuanHuyen.Trim();
        if (!string.IsNullOrWhiteSpace(dto.TinhThanh)) item.TinhThanh = dto.TinhThanh.Trim();

        _khuVucRepo.Update(item);
        await _uow.SaveChangesAsync(cancellationToken);

        return new KhuVucAdminDto(item.Id, item.TenPhuong, item.QuanHuyen, item.TinhThanh);
    }
}

public record XoaKhuVucCommand(string Id) : IRequest<string>;

public class XoaKhuVucCommandHandler : IRequestHandler<XoaKhuVucCommand, string>
{
    private readonly IRepository<KhuVuc> _khuVucRepo;
    private readonly IUnitOfWork _uow;

    public XoaKhuVucCommandHandler(IRepository<KhuVuc> khuVucRepo, IUnitOfWork uow)
    {
        _khuVucRepo = khuVucRepo;
        _uow = uow;
    }

    public async Task<string> Handle(XoaKhuVucCommand request, CancellationToken cancellationToken)
    {
        var item = await _khuVucRepo.GetByIdAsync(request.Id, cancellationToken);
        if (item == null)
            throw new NotFoundException("Không tìm thấy khu vực.");

        _khuVucRepo.Delete(item);
        await _uow.SaveChangesAsync(cancellationToken);

        return "Xóa khu vực thành công!";
    }
}

// --- TRƯỜNG HỌC COMMANDS ---

public record TaoTruongHocCommand(TruongHocCrudDto Dto) : IRequest<TruongHocAdminDto>;

public class TaoTruongHocCommandHandler : IRequestHandler<TaoTruongHocCommand, TruongHocAdminDto>
{
    private readonly IRepository<TruongHoc> _truongHocRepo;
    private readonly IUnitOfWork _uow;

    public TaoTruongHocCommandHandler(IRepository<TruongHoc> truongHocRepo, IUnitOfWork uow)
    {
        _truongHocRepo = truongHocRepo;
        _uow = uow;
    }

    public async Task<TruongHocAdminDto> Handle(TaoTruongHocCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;
        if (string.IsNullOrWhiteSpace(dto.TenTruong) || string.IsNullOrWhiteSpace(dto.TenVietTat))
            throw new BadRequestException("Tên trường học và tên viết tắt là bắt buộc.");

        if ((dto.KinhDo == 0 && dto.ViDo == 0)
            || dto.KinhDo < -180 || dto.KinhDo > 180
            || dto.ViDo < -90 || dto.ViDo > 90)
        {
            throw new BadRequestException("Tọa độ trường học không hợp lệ (Kinh độ phải trong [-180, 180], Vĩ độ trong [-90, 90] và không được để (0, 0)).");
        }

        var id = string.IsNullOrWhiteSpace(dto.Id) ? "th-" + Guid.NewGuid().ToString()[..6] : dto.Id.Trim();
        if (await _truongHocRepo.GetByIdAsync(id, cancellationToken) != null)
            throw new ConflictException($"Mã trường học '{id}' đã tồn tại trong hệ thống.");

        var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
        var toaDo = geometryFactory.CreatePoint(new Coordinate(dto.KinhDo, dto.ViDo));

        var item = new TruongHoc
        {
            Id = id,
            TenTruong = dto.TenTruong.Trim(),
            TenVietTat = dto.TenVietTat.Trim(),
            DiaChi = dto.DiaChi ?? "TP. Cần Thơ",
            KinhDo = dto.KinhDo,
            ViDo = dto.ViDo,
            BanDoX = dto.BanDoX,
            BanDoY = dto.BanDoY,
            ToaDo = toaDo
        };

        await _truongHocRepo.AddAsync(item, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return new TruongHocAdminDto(item.Id, item.TenTruong, item.TenVietTat, item.DiaChi, item.KinhDo, item.ViDo, item.BanDoX, item.BanDoY);
    }
}

public record CapNhatTruongHocCommand(string Id, TruongHocCrudDto Dto) : IRequest<TruongHocAdminDto>;

public class CapNhatTruongHocCommandHandler : IRequestHandler<CapNhatTruongHocCommand, TruongHocAdminDto>
{
    private readonly IRepository<TruongHoc> _truongHocRepo;
    private readonly IUnitOfWork _uow;

    public CapNhatTruongHocCommandHandler(IRepository<TruongHoc> truongHocRepo, IUnitOfWork uow)
    {
        _truongHocRepo = truongHocRepo;
        _uow = uow;
    }

    public async Task<TruongHocAdminDto> Handle(CapNhatTruongHocCommand request, CancellationToken cancellationToken)
    {
        var item = await _truongHocRepo.GetByIdAsync(request.Id, cancellationToken);
        if (item == null)
            throw new NotFoundException("Không tìm thấy trường học.");

        var dto = request.Dto;
        if (!string.IsNullOrWhiteSpace(dto.TenTruong)) item.TenTruong = dto.TenTruong.Trim();
        if (!string.IsNullOrWhiteSpace(dto.TenVietTat)) item.TenVietTat = dto.TenVietTat.Trim();
        if (!string.IsNullOrWhiteSpace(dto.DiaChi)) item.DiaChi = dto.DiaChi.Trim();

        if (dto.KinhDo != 0 || dto.ViDo != 0)
        {
            if (dto.KinhDo == 0 || dto.ViDo == 0 || dto.KinhDo < -180 || dto.KinhDo > 180 || dto.ViDo < -90 || dto.ViDo > 90)
                throw new BadRequestException("Tọa độ trường học không hợp lệ (Kinh độ phải trong [-180, 180], Vĩ độ trong [-90, 90] và không được bằng 0).");

            item.KinhDo = dto.KinhDo;
            item.ViDo = dto.ViDo;
            var geometryFactory = NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);
            item.ToaDo = geometryFactory.CreatePoint(new Coordinate(item.KinhDo, item.ViDo));
        }

        if (dto.BanDoX.HasValue) item.BanDoX = dto.BanDoX.Value;
        if (dto.BanDoY.HasValue) item.BanDoY = dto.BanDoY.Value;

        _truongHocRepo.Update(item);
        await _uow.SaveChangesAsync(cancellationToken);

        return new TruongHocAdminDto(item.Id, item.TenTruong, item.TenVietTat, item.DiaChi, item.KinhDo, item.ViDo, item.BanDoX, item.BanDoY);
    }
}

public record XoaTruongHocCommand(string Id) : IRequest<string>;

public class XoaTruongHocCommandHandler : IRequestHandler<XoaTruongHocCommand, string>
{
    private readonly IRepository<TruongHoc> _truongHocRepo;
    private readonly IUnitOfWork _uow;

    public XoaTruongHocCommandHandler(IRepository<TruongHoc> truongHocRepo, IUnitOfWork uow)
    {
        _truongHocRepo = truongHocRepo;
        _uow = uow;
    }

    public async Task<string> Handle(XoaTruongHocCommand request, CancellationToken cancellationToken)
    {
        var item = await _truongHocRepo.GetByIdAsync(request.Id, cancellationToken);
        if (item == null)
            throw new NotFoundException("Không tìm thấy trường học.");

        _truongHocRepo.Delete(item);
        await _uow.SaveChangesAsync(cancellationToken);

        return "Xóa trường học thành công!";
    }
}

// --- TIỆN ÍCH COMMANDS ---

public record TaoTienIchCommand(TienIchCrudDto Dto) : IRequest<TienIchAdminDto>;

public class TaoTienIchCommandHandler : IRequestHandler<TaoTienIchCommand, TienIchAdminDto>
{
    private readonly IRepository<TienIch> _tienIchRepo;
    private readonly IUnitOfWork _uow;

    public TaoTienIchCommandHandler(IRepository<TienIch> tienIchRepo, IUnitOfWork uow)
    {
        _tienIchRepo = tienIchRepo;
        _uow = uow;
    }

    public async Task<TienIchAdminDto> Handle(TaoTienIchCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;
        if (string.IsNullOrWhiteSpace(dto.TenTienIch))
            throw new BadRequestException("Tên tiện ích là bắt buộc.");

        var id = string.IsNullOrWhiteSpace(dto.Id) ? "t-" + Guid.NewGuid().ToString()[..6] : dto.Id.Trim();
        if (await _tienIchRepo.GetByIdAsync(id, cancellationToken) != null)
            throw new ConflictException($"Mã ID tiện ích '{id}' đã tồn tại trong hệ thống.");

        var maTienIch = string.IsNullOrWhiteSpace(dto.MaTienIch) ? "ti-" + Guid.NewGuid().ToString()[..6] : dto.MaTienIch.Trim();
        if ((await _tienIchRepo.FindAsync(t => t.MaTienIch.ToLower() == maTienIch.ToLower(), cancellationToken)).Any())
            throw new ConflictException($"Mã tiện ích '{maTienIch}' đã tồn tại trong hệ thống.");

        var item = new TienIch
        {
            Id = id,
            MaTienIch = maTienIch,
            TenTienIch = dto.TenTienIch.Trim(),
            IconName = dto.IconName ?? "check"
        };

        await _tienIchRepo.AddAsync(item, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return new TienIchAdminDto(item.Id, item.MaTienIch, item.TenTienIch, item.IconName);
    }
}

public record CapNhatTienIchCommand(string Id, TienIchCrudDto Dto) : IRequest<TienIchAdminDto>;

public class CapNhatTienIchCommandHandler : IRequestHandler<CapNhatTienIchCommand, TienIchAdminDto>
{
    private readonly IRepository<TienIch> _tienIchRepo;
    private readonly IUnitOfWork _uow;

    public CapNhatTienIchCommandHandler(IRepository<TienIch> tienIchRepo, IUnitOfWork uow)
    {
        _tienIchRepo = tienIchRepo;
        _uow = uow;
    }

    public async Task<TienIchAdminDto> Handle(CapNhatTienIchCommand request, CancellationToken cancellationToken)
    {
        var item = await _tienIchRepo.GetByIdAsync(request.Id, cancellationToken);
        if (item == null)
            throw new NotFoundException("Không tìm thấy tiện ích.");

        var dto = request.Dto;
        if (!string.IsNullOrWhiteSpace(dto.TenTienIch)) item.TenTienIch = dto.TenTienIch.Trim();
        if (!string.IsNullOrWhiteSpace(dto.MaTienIch))
        {
            var maMoi = dto.MaTienIch.Trim();
            if ((await _tienIchRepo.FindAsync(t => t.Id != item.Id && t.MaTienIch.ToLower() == maMoi.ToLower(), cancellationToken)).Any())
                throw new ConflictException($"Mã tiện ích '{maMoi}' đã tồn tại trong hệ thống.");
            item.MaTienIch = maMoi;
        }
        if (!string.IsNullOrWhiteSpace(dto.IconName)) item.IconName = dto.IconName.Trim();

        _tienIchRepo.Update(item);
        await _uow.SaveChangesAsync(cancellationToken);

        return new TienIchAdminDto(item.Id, item.MaTienIch, item.TenTienIch, item.IconName);
    }
}

public record XoaTienIchCommand(string Id) : IRequest<string>;

public class XoaTienIchCommandHandler : IRequestHandler<XoaTienIchCommand, string>
{
    private readonly IRepository<TienIch> _tienIchRepo;
    private readonly IUnitOfWork _uow;

    public XoaTienIchCommandHandler(IRepository<TienIch> tienIchRepo, IUnitOfWork uow)
    {
        _tienIchRepo = tienIchRepo;
        _uow = uow;
    }

    public async Task<string> Handle(XoaTienIchCommand request, CancellationToken cancellationToken)
    {
        var item = await _tienIchRepo.GetByIdAsync(request.Id, cancellationToken);
        if (item == null)
            throw new NotFoundException("Không tìm thấy tiện ích.");

        _tienIchRepo.Delete(item);
        await _uow.SaveChangesAsync(cancellationToken);

        return "Xóa tiện ích thành công!";
    }
}

