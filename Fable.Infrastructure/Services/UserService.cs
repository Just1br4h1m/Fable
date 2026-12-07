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
        string normalizedEmail = register.Email.Trim().ToLowerInvariant();
        
        string emailHash = _hashingService.ComputeDeterministicHash(normalizedEmail);
        string userNameHash = _hashingService.ComputeDeterministicHash(register.UserName);
        string telephoneHash = _hashingService.ComputeDeterministicHash(register.Telephone);

        UserEntity userEntity = new UserEntity
        {
            DisplayName = register.DisplayName,
            UserName = register.UserName,
            UserNameHash = userNameHash,
            Gender = register.Gender,
            Telephone = register.Telephone,
            DateOfBirth = register.DateOfBirth,
            
            Role = Role.User,
            Email = register.Email,
            EmailHash = emailHash,
            TelephoneHash = telephoneHash,
            
            IsActive = true,
            Created = DateTime.UtcNow,
            Modified = DateTime.UtcNow
        };
        
        //Password Hashing
        string passwordHash = _hashingService.HashPassword(userEntity, register.Password);
        userEntity.PasswordHash = passwordHash;
        
        await _userRepository.CreateAsync(userEntity, cancellationToken);
        return userEntity.Id;
    }

    public async Task<TokenDto> LoginAsync(LoginDto login, CancellationToken cancellationToken)
    {
        string normalizedEmail = login.Email.Trim().ToLowerInvariant();
        
        UserEntity? userEntity = await _userRepository.GetByEmailHashAsync(normalizedEmail, cancellationToken);
        if (userEntity == null)
            throw new ArgumentException($"User with email {login.Email} not found");
        
        bool isValid = _hashingService.ValidatePassword(userEntity, login.Password, userEntity.PasswordHash);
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
        string normalizedEmail = user.Email.Trim().ToLowerInvariant();
        
        UserEntity? userEntity = await _userRepository.GetAsync(userId, cancellationToken);
        if (userEntity == null)
            throw new ArgumentException($"User with id {userId} not found");

        string telephoneHash =
            _hashingService.ComputeDeterministicHash(user.Telephone ?? throw new ArgumentException());
        
        string emailHash = 
            _hashingService.ComputeDeterministicHash(normalizedEmail ?? throw new ArgumentException());
        
        _mapper.Map(user, userEntity);
        
        userEntity.TelephoneHash = telephoneHash;
        userEntity.EmailHash = emailHash;
        userEntity.Modified = DateTime.UtcNow;
        
        await _userRepository.UpdateAsync(userEntity, cancellationToken);

        return _mapper.Map<UserDto>(userEntity);
    }

    public async Task<TokenDto> RefreshTokenAsync(Guid userId, string refreshToken, CancellationToken cancellationToken)
    {
        TokenDto token = await _authenticationService.RefreshTokenAsync(userId, refreshToken, cancellationToken);
        return token;
    }

    public async Task LogOutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        await _authenticationService.RevokeAsync(refreshToken, cancellationToken);
    }
    
}