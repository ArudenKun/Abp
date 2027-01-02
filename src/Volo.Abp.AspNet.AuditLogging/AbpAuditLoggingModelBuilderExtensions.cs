using System.Data.Entity;
using Volo.Abp.AuditLogging;

namespace Volo.Abp.AuditLogging;

public static class AbpAuditLoggingModelBuilderExtensions
{
    public static void ConfigureAuditLogging(this DbModelBuilder modelBuilder)
    {
        Check.NotNull(modelBuilder, nameof(modelBuilder));

        var auditLog = modelBuilder.Entity<AuditLog>();
        auditLog.ToTable("AbpAuditLogs");
        auditLog.HasKey(x => x.Id);
        auditLog.Ignore(x => x.ExtraProperties);
        auditLog.Ignore(x => x.ConcurrencyStamp);
        auditLog.Property(x => x.ApplicationName).HasMaxLength(128);
        auditLog.Property(x => x.UserName).HasMaxLength(256);
        auditLog.Property(x => x.TenantName).HasMaxLength(128);
        auditLog.Property(x => x.ImpersonatorUserName).HasMaxLength(256);
        auditLog.Property(x => x.ImpersonatorTenantName).HasMaxLength(128);
        auditLog.Property(x => x.ClientIpAddress).HasMaxLength(64);
        auditLog.Property(x => x.ClientName).HasMaxLength(128);
        auditLog.Property(x => x.ClientId).HasMaxLength(128);
        auditLog.Property(x => x.CorrelationId).HasMaxLength(128);
        auditLog.Property(x => x.BrowserInfo).HasMaxLength(1024);
        auditLog.Property(x => x.HttpMethod).HasMaxLength(16);
        auditLog.Property(x => x.Url).HasMaxLength(2048);
        auditLog.Property(x => x.Comments).HasMaxLength(2048);
        auditLog.HasIndex(x => x.ExecutionTime);
        auditLog.HasIndex(x => x.UserId);
        auditLog.HasIndex(x => x.HttpMethod);
        auditLog.HasIndex(x => x.HttpStatusCode);
        auditLog.HasMany(x => x.Actions).WithRequired().HasForeignKey(x => x.AuditLogId);
        auditLog.HasMany(x => x.EntityChanges).WithRequired().HasForeignKey(x => x.AuditLogId);

        var action = modelBuilder.Entity<AuditLogAction>();
        action.ToTable("AbpAuditLogActions");
        action.HasKey(x => x.Id);
        action.Ignore(x => x.ExtraProperties);
        action.Property(x => x.ServiceName).HasMaxLength(256);
        action.Property(x => x.MethodName).HasMaxLength(256);
        action.Property(x => x.Parameters).HasMaxLength(4096);

        var entityChange = modelBuilder.Entity<EntityChange>();
        entityChange.ToTable("AbpEntityChanges");
        entityChange.HasKey(x => x.Id);
        entityChange.Ignore(x => x.ExtraProperties);
        entityChange.Property(x => x.EntityId).HasMaxLength(256);
        entityChange.Property(x => x.EntityTypeFullName).HasMaxLength(512);
        entityChange.HasMany(x => x.PropertyChanges).WithRequired().HasForeignKey(x => x.EntityChangeId);
        entityChange.HasIndex(x => x.AuditLogId);
        entityChange.HasIndex(x => x.ChangeTime);

        var propertyChange = modelBuilder.Entity<EntityPropertyChange>();
        propertyChange.ToTable("AbpEntityPropertyChanges");
        propertyChange.HasKey(x => x.Id);
        propertyChange.Property(x => x.PropertyName).HasMaxLength(256);
        propertyChange.Property(x => x.PropertyTypeFullName).HasMaxLength(512);

        var excelFile = modelBuilder.Entity<AuditLogExcelFile>();
        excelFile.ToTable("AbpAuditLogExcelFiles");
        excelFile.HasKey(x => x.Id);
        excelFile.Property(x => x.FileName).IsRequired().HasMaxLength(256);
    }
}
