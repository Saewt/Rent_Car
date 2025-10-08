using AutoMapper;
using Microsoft.AspNetCore.Identity.Data;
using Rentcar.Models;
using Rentcar.DTOS;

namespace Rentcar.Mappers;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // ---- Car maps ----
        CreateMap<Car, CarListItemDto>()
            .ForMember(d => d.Brand,        o => o.MapFrom(s => s.VehicleModel.Brand.Name))
            .ForMember(d => d.Model,        o => o.MapFrom(s => s.VehicleModel.Name))
            .ForMember(d => d.ImageUrl,     o => o.MapFrom(s => s.ImageUrl))
            .ForMember(d => d.Transmission, o => o.MapFrom(s => s.Transmission.ToString()))
            .ForMember(d => d.FuelType,     o => o.MapFrom(s => s.FuelType.ToString()))
            .ForMember(d => d.Status,       o => o.MapFrom(s => s.Status.ToString()))
            .ForMember(d => d.Price,        o => o.MapFrom(s => s.Price));

        CreateMap<Car, CarDetailDto>()
            .ForMember(d => d.Brand,      o => o.MapFrom(s => s.VehicleModel.Brand.Name))
            .ForMember(d => d.Model,      o => o.MapFrom(s => s.VehicleModel.Name))
            .ForMember(d => d.BranchName, o => o.MapFrom(s => s.Branch.Name))
            .ForMember(d=>d.Status,     o => o.MapFrom(s => s.Status.ToString()));

        CreateMap<CarCreateDto, Car>()
            .ForMember(d => d.CreatedAtUtc, o => o.MapFrom(_ => DateTime.UtcNow))
            .ForMember(d => d.UpdatedAtUtc, o => o.MapFrom(_ => DateTime.UtcNow))
            .ForMember(d => d.Status,       o => o.MapFrom(_ => CarStatus.Available))
            .ForMember(d => d.Id,           o => o.Ignore())
            .ForMember(d => d.VehicleModel, o => o.Ignore())
            .ForMember(d => d.Branch,       o => o.Ignore())
            .ForMember(d => d.Rentals,      o => o.Ignore());

        CreateMap<CarUpdateDto, Car>()
            .ForMember(d => d.VehicleModelId, o => o.Condition(s => s.VehicleModelId.HasValue))
            .ForMember(d => d.BranchId,      o => o.Condition(s => s.BranchId.HasValue))
            .ForMember(d => d.Plate,         o => o.Condition(s => !string.IsNullOrWhiteSpace(s.Plate)))
            .ForMember(d => d.Year,          o => o.Condition(s => s.Year.HasValue))
            .ForMember(d => d.Price,         o => o.Condition(s => s.Price.HasValue))
            .ForMember(d => d.Seats,         o => o.Condition(s => s.Seats.HasValue))
            .ForMember(d => d.Kilometers,    o => o.Condition(s => s.Kilometers.HasValue))
            .ForMember(d => d.Transmission,  o => o.Condition(s => s.Transmission.HasValue))
            .ForMember(d => d.FuelType,      o => o.Condition(s => s.FuelType.HasValue))
            .ForMember(d => d.Status,        o => o.Condition(s => s.Status.HasValue))
            .ForMember(d => d.CarType,       o => o.Condition(s => s.CarType.HasValue))
            .ForMember(d => d.CreatedAtUtc,  o => o.Ignore())
            .ForMember(d => d.UpdatedAtUtc,  o => o.Ignore())
            .ForMember(d => d.Id,            o => o.Ignore())
            .ForMember(d => d.VehicleModel,  o => o.Ignore())
            .ForMember(d => d.Branch,        o => o.Ignore())
            .ForMember(d => d.Rentals,       o => o.Ignore());

        // ---- Brand / Model maps ----
        CreateMap<Brand, BrandDto>();
        CreateMap<VehicleModel, VehicleModelDto>()
            .ForMember(dest => dest.BrandName, opt => opt.MapFrom(src => src.Brand.Name));

        // ---- Identity / User map (varsa) ----
        CreateMap<RegisterRequestDto, User>()
            .ForMember(d => d.PasswordHash, o => o.Ignore())
            .ForMember(d => d.PasswordSalt, o => o.Ignore())
            .ForMember(d => d.CreatedAtUtc, o => o.MapFrom(_ => DateTime.UtcNow))
            .ForMember(d => d.Role,         o => o.MapFrom(_ => UserRole.User));

        // ---- Rental -> RentalListItemDto ----
        CreateMap<Rental, RentalListItemDto>()
            .ForMember(d => d.CarName, o => o.MapFrom(s =>
                s.Car != null && s.Car.VehicleModel != null && s.Car.VehicleModel.Brand != null
                    ? $"{s.Car.VehicleModel.Brand.Name} {s.Car.VehicleModel.Name} {s.Car.Year}"
                    : string.Empty))
            .ForMember(d => d.UserFullName, o => o.MapFrom(s =>
                s.User != null ? (s.User.FirstName + " " + s.User.LastName) : string.Empty))
            .ForMember(d => d.UserEmail,    o => o.MapFrom(s => s.User != null ? s.User.Email : string.Empty))
            .ForMember(d => d.CustomerTckn, o => o.MapFrom(s => s.User != null ? s.User.Tckn  : string.Empty))
            .ForMember(d => d.RentStatus,   o => o.MapFrom(s => s.IsActive ? "Active" : "Deactive"))
            .ForMember(d => d.UserId,       o => o.MapFrom(s => s.UserId))
            .ForMember(d => d.Price,        o => o.MapFrom(s => s.Price)); // NOTE: Entity'de TotalPrice kullanıyorsan burayı ona göre değiştir.

        // ---- Rental -> UserRentalDto ----
        CreateMap<Rental, UserRentalDto>()
            .ForMember(d => d.CarName, o => o.MapFrom(s =>
                s.Car != null && s.Car.VehicleModel != null && s.Car.VehicleModel.Brand != null
                    ? $"{s.Car.VehicleModel.Brand.Name} {s.Car.VehicleModel.Name} {s.Car.Year}"
                    : string.Empty))
            .ForMember(d => d.CarPlate,   o => o.MapFrom(s => s.Car != null ? s.Car.Plate : string.Empty))
            .ForMember(d => d.BranchName, o => o.MapFrom(s => s.Car != null && s.Car.Branch != null ? s.Car.Branch.Name : string.Empty))
            .ForMember(d => d.Status,     o => o.MapFrom(s => s.IsActive ? "Active" : "Deactive"))
            .ForMember(d => d.Price,      o => o.MapFrom(s => s.Price))    
            .ForMember(d => d.CreatedAtUtc, o => o.MapFrom(s => s.CreatedAtUtc));

        // ---- RentalCreateDto -> Rental ----
        CreateMap<RentalCreateDto, Rental>()
            .ForMember(d => d.Id,           o => o.Ignore())
            .ForMember(d => d.UserId,       o => o.Ignore()) // UserId'yi controller'da Claims'den set et.
            .ForMember(d => d.IsActive,     o => o.MapFrom(_ => true))
            .ForMember(d => d.CreatedAtUtc, o => o.MapFrom(_ => DateTime.UtcNow))
            .ForMember(d => d.Car,          o => o.Ignore())
            .ForMember(d => d.User,         o => o.Ignore())
            .ForMember(d => d.Price,        o => o.Ignore()); // Fiyatı servis içinde hesaplıyorsan ignore et.

        // ---- UpdateRentalStatusDto -> Rental ----
        CreateMap<UpdateRentalStatusDto, Rental>()
            .ForMember(d => d.IsActive, o => o.MapFrom(s => s.IsActive));
    }
}
