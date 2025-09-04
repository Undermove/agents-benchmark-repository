public void ConfigureServices(IServiceCollection services)
{
    services.AddControllers();
    services.AddEndpointsApiExplorer();
    services.AddSwaggerGen();

    // Register new services
    services.AddSingleton<INotificationRepository, InMemoryNotificationRepository>();
    services.AddScoped<IMailService, BasicMailService>();
    services.AddScoped<NotificationScheduler>();

    // Register hosted service
    services.AddHostedService<OverdueNotificationHostedService>();
}
