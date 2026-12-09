using Fable.Application.Abstractions.Repositories;
using Fable.Application.Abstractions.Services;
using Fable.Infrastructure.Contexts;
using Fable.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Fable.Infrastructure.Services;

public static class BuildInfrastructure
{
    public static IServiceCollection RegisterServices(
        this IServiceCollection services,
        IConfiguration configuration,
        string? connectionString)
    {
        services.AddDbContext<FableContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"))
                .UseSnakeCaseNamingConvention());

        services.AddScoped<IBoardSectionRepository, BoardSectionRepository>();
        services.AddScoped<ICacheRepository, CacheRepository>();
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IMemberRepository, MemberRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserBoardRepository, UserBoardRepository>();
        services.AddScoped<IUserInterestRepository, UserInterestRepository>();
        services.AddScoped<IUniversityRepository, UniversityRepository>();
        
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IApplicationManagementService, ApplicationManagementService>();
        services.AddScoped<IBoardManagementService, BoardManagementService>();
        services.AddScoped<IConversationManagementService, ConversationManagementService>();
        services.AddScoped<IEncryptionService, EncryptionService>();
        services.AddScoped<IHashingService, HashingService>();
        services.AddScoped<IRoomManagementService, RoomManagementService>();
        services.AddScoped<IUserService, UserService>();
        
        return services;
    }
}