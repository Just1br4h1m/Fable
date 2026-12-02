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

        services.AddScoped<ICacheRepository, CacheRepository>();
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IConversationManagementService, ConversationManagementService>();
        services.AddScoped<IHashingService, HashingService>();
        services.AddScoped<IRoomManagementService, RoomManagementService>();
        services.AddScoped<IUserService, UserService>();
        
        return services;
    }
}