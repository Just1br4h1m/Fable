using Fable.Application.Models.Board;
using Fable.Application.Models.University;
using Fable.Application.Models.User;
using Fable.Domain.Entities;

namespace Fable.Infrastructure.Profile;

public class MappingProfile: AutoMapper.Profile
{
    public MappingProfile()
    {
        CreateMap<UserEntity, UserDto>();
        CreateMap<UserUpdateDto, UserEntity>();

        CreateMap<BoardUpdateDto, UserBoardEntity>();
        CreateMap<UserInterestEntity, InterestDetailsDto>()
            .ForMember(destination => destination.Text,
                options => options.MapFrom(source => source.Text ?? string.Empty));
        CreateMap<UserBoardEntity, BoardDetailsDto>()
            .ForMember(destination => destination.DisplayName,
                options => options.MapFrom(source => source.User.DisplayName ?? "New Name"))
            .ForMember(destination => destination.UserId,
                options => options.MapFrom(source => source.UserId))
            .ForMember(destination => destination.DateOfBirth,
                options => options.MapFrom(source => source.User.DateOfBirth))
            .ForMember(destination => destination.Gender,
                options => options.MapFrom(source => source.User.Gender))
            .ForMember(destination => destination.UniversityName,
                options => options.MapFrom(source => source.University != null ? source.University.Name : null));
        CreateMap<UniversityEntity, UniversityDetailsDto>();
        CreateMap<UniversityDto, UniversityEntity>();
    }
}