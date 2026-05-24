using System.Reflection;
using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Entities;
using ChatbotApp.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;

namespace ChatbotApp.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext, IUnitOfWork
{
    private readonly AuditableEntitySaveChangesInterceptor _auditableInterceptor;
    private readonly DispatchDomainEventsInterceptor _domainEventsInterceptor;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        AuditableEntitySaveChangesInterceptor auditableInterceptor,
        DispatchDomainEventsInterceptor domainEventsInterceptor)
        : base(options)
    {
        _auditableInterceptor = auditableInterceptor;
        _domainEventsInterceptor = domainEventsInterceptor;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(_auditableInterceptor, _domainEventsInterceptor);
        base.OnConfiguring(optionsBuilder);
    }
}
