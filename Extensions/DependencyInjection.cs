namespace ManikantPortFolio.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddPortfolio(
        this IServiceCollection services,
        IConfiguration config
    )
    {
        services.AddControllersWithViews();
        services.AddHttpContextAccessor();
        services.AddDbContext<ApplicationDbContext>(o =>
            o.UseSqlServer(
                config.GetConnectionString("Portfolio")
                    ?? throw new InvalidOperationException("Configure ConnectionStrings:Portfolio")
            )
        );
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<ISeedRepository, SeedRepository>();
        services.AddScoped<IProfileRepository, ProfileRepository>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<IExperienceRepository, ExperienceRepository>();
        services.AddScoped<IExperienceService, ExperienceService>();
        services.AddScoped<ISkillRepository, SkillRepository>();
        services.AddScoped<ISkillService, SkillService>();
        if (config.GetValue<bool>("Demo"))
            services.AddScoped<IPublicRepository, DemoRepository>();
        else
            services.AddScoped<IPublicRepository, PublicRepository>();
        services.AddScoped<ISiteService, SiteService>();
        services.AddScoped<IContactRepository, ContactRepository>();
        services.AddScoped<IContactService, ContactService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IAdminRepository, AdminRepository>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IFileService, FileService>();
        services.AddScoped<IInteractionService, InteractionService>();
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<IOutboxService, OutboxService>();
        services.AddHttpClient<IGeminiService, GeminiService>().RemoveAllLoggers();
        if (!config.GetValue<bool>("Demo"))
            services.AddHostedService<MailWorker>();
        services.IdentityServices();
        services.AddScoped<IPublicApiService, PublicApiService>();
        return services;
    }
}
