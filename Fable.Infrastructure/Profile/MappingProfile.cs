using Fable.Application.Models.User;
using Fable.Domain.Entities;

namespace Fable.Infrastructure.Profile;

public class MappingProfile: AutoMapper.Profile
{
    public MappingProfile()
    {
        CreateMap<UserEntity, UserDto>();
        CreateMap<UserUpdateDto, UserEntity>();
    }
}