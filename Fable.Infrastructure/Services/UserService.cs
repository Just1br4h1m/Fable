using AutoMapper;
using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Application.Models;
using Fable.Application.Models.User;
using Fable.Domain.Entities;
using Fable.Domain.Enums;

namespace Fable.Infrastructure.Services;

public sealed class UserService: IUserService
{
    private readonly IAuthenticationService _authenticationService;
    private readonly IHashingService _hashingService;
    private readonly IMapper _mapper;
    private readonly IUserRepository _userRepository;

    public UserService(
        IAuthenticationService authenticationService,
        IHashingService hashingService,
        IMapper mapper, 
        IUserRepository userRepository
        )
    {
        _authenticationService = authenticationService;
        _hashingService = hashingService;
        _mapper = mapper;
        _userRepository = userRepository;
    }
    
    public async Task<Guid> RegisterAsync(RegisterDto register, CancellationToken cancellationToken)
    {
        PasswordDto password = _hashingService.CreateHashAndSalt(register.Password);
        string emailHash = _hashingService.ComputeDeterministicHash(register.Email);
        string telephoneHash = _hashingService.ComputeDeterministicHash(register.Telephone);

        UserEntity userEntity = new UserEntity
        {
            DisplayName = register.DisplayName,
            UserName = register.UserName,
            Gender = register.Gender,
            Telephone = register.Telephone,
            DateOfBirth = register.DateOfBirth,
            
            Role = Role.User,
            Email = register.Email,
            EmailHash = emailHash,
            TelephoneHash = telephoneHash,
            PasswordHash = password.PasswordHash,
            PasswordSalt = password.PasswordSalt,
            
            IsActive = true,
            Created = DateTime.UtcNow,
            Modified = DateTime.UtcNow
        };
        
        await _userRepository.CreateAsync(userEntity, cancellationToken);
        return userEntity.Id;
    }

    public async Task<TokenDto> LoginAsync(LoginDto login, CancellationToken cancellationToken)
    {
        UserEntity? userEntity = await _userRepository.GetByEmailAsync(login.Email, cancellationToken);
        if (userEntity == null)
            throw new ArgumentException($"User with email {login.Email} not found");
        
        bool isValid = _hashingService.ValidatePassword(login.Password, userEntity.PasswordHash, userEntity.PasswordSalt);
        if (!isValid)
            throw new ArgumentException($"Email or password is incorrect");
        
        TokenDto fullToken = await _authenticationService.CreateTokenAsync(userEntity, cancellationToken);
        return fullToken;
    }

    public async Task<UserDto> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        UserEntity? userEntity = await _userRepository.GetAsync(userId, cancellationToken);
        if (userEntity == null)
            throw new ArgumentException($"User with id {userId} not found");
        
        return _mapper.Map<UserDto>(userEntity);
    }

    public async Task<bool> DeleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        UserEntity? userEntity = await _userRepository.GetAsync(userId, cancellationToken);
        if (userEntity == null)
            return false;
        
        await _userRepository.DeleteAsync(userEntity, cancellationToken);
        return true;
    }

    public async Task<UserDto> UpdateAsync(Guid userId, UserUpdateDto user, CancellationToken cancellationToken)
    {
        UserEntity? userEntity = await _userRepository.GetAsync(userId, cancellationToken);
        if (userEntity == null)
            throw new ArgumentException($"User with id {userId} not found");

        string telephoneHash =
            _hashingService.ComputeDeterministicHash(user.Telephone ?? throw new ArgumentException());
        
        _mapper.Map(user, userEntity);
        userEntity.TelephoneHash = telephoneHash;
        userEntity.Modified = DateTime.UtcNow;
        
        await _userRepository.UpdateAsync(userEntity, cancellationToken);

        return _mapper.Map<UserDto>(userEntity);
    }

    public async Task<TokenDto> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        TokenDto token = await _authenticationService.RefreshTokenAsync(refreshToken, cancellationToken);
        return token;
    }
}