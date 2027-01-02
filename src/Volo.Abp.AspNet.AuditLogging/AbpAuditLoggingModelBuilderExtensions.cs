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
        auditLog.Property(x => x.ConcurrencyStamp).IsRequired().HasMaxLength(40);
        auditLog.Property(x => x.ApplicationName).HasMaxLength(96);
        auditLog.Property(x => x.UserName).HasMaxLength(256);
        auditLog.Property(x => x.TenantName).HasMaxLength(64);
        auditLog.Property(x => x.ImpersonatorUserName).HasMaxLength(256);
        auditLog.Property(x => x.ImpersonatorTenantName).HasMaxLength(64);
        auditLog.Property(x => x.ClientIpAddress).HasMaxLength(64);
        auditLog.Property(x => x.ClientName).HasMaxLength(128);
        auditLog.Property(x => x.ClientId).HasMaxLength(64);
        auditLog.Property(x => x.CorrelationId).HasMaxLength(64);
        auditLog.Property(x => x.BrowserInfo).HasMaxLength(512);
        auditLog.Property(x => x.HttpMethod).HasMaxLength(16);
        auditLog.Property(x => x.Url).HasMaxLength(256);
        auditLog.Property(x => x.Comments).HasMaxLength(256);
        auditLog
            .HasIndex(x => new { x.TenantId, x.ExecutionTime })
            .HasName("IX_AbpAuditLogs_TenantId_ExecutionTime");
        auditLog
            .HasIndex(x => new { x.TenantId, x.UserId, x.ExecutionTime })
            .HasName("IX_AbpAuditLogs_TenantId_UserId_ExecutionTime");
        auditLog.HasMany(x => x.Actions).WithRequired().HasForeignKey(x => x.AuditLogId);
        auditLog.HasMany(x => x.EntityChanges).WithRequired().HasForeignKey(x => x.AuditLogId);

        var action = modelBuilder.Entity<AuditLogAction>();
        action.ToTable("AbpAuditLogActions");
        action.HasKey(x => x.Id);
        action.Ignore(x => x.ExtraProperties);
        action.Property(x => x.ServiceName).HasMaxLength(256);
        action.Property(x => x.MethodName).HasMaxLength(128);
        action.Property(x => x.Parameters).HasMaxLength(2000);
        action.HasIndex(x => x.AuditLogId).HasName("IX_AbpAuditLogActions_AuditLogId");
        action
            .HasIndex(x => new { x.TenantId, x.ServiceName, x.MethodName, x.ExecutionTime })
            .HasName("IX_AbpAuditLogActions_TenantId_ServiceName_MethodName_ExecutionTime");

        var entityChange = modelBuilder.Entity<EntityChange>();
        entityChange.ToTable("AbpEntityChanges");
        entityChange.HasKey(x => x.Id);
        entityChange.Ignore(x => x.ExtraProperties);
        entityChange.Property(x => x.EntityId).HasMaxLength(128);
        entityChange.Property(x => x.EntityTypeFullName).IsRequired().HasMaxLength(512);
        entityChange.HasMany(x => x.PropertyChanges).WithRequired().HasForeignKey(x => x.EntityChangeId);
        entityChange.HasIndex(x => x.AuditLogId).HasName("IX_AbpEntityChanges_AuditLogId");
        entityChange
            .HasIndex(x => new { x.TenantId, x.EntityTypeFullName, x.EntityId })
            .HasName("IX_AbpEntityChanges_TenantId_EntityTypeFullName_EntityId");

        var propertyChange = modelBuilder.Entity<EntityPropertyChange>();
        propertyChange.ToTable("AbpEntityPropertyChanges");
        propertyChange.HasKey(x => x.Id);
        propertyChange.Property(x => x.PropertyName).IsRequired().HasMaxLength(128);
        propertyChange.Property(x => x.PropertyTypeFullName).IsRequired().HasMaxLength(512);
        propertyChange.Property(x => x.NewValue).HasMaxLength(512);
        propertyChange.Property(x => x.OriginalValue).HasMaxLength(512);
        propertyChange
            .HasIndex(x => x.EntityChangeId)
            .HasName("IX_AbpEntityPropertyChanges_EntityChangeId");

        var excelFile = modelBuilder.Entity<AuditLogExcelFile>();
        excelFile.ToTable("AbpAuditLogExcelFiles");
        excelFile.HasKey(x => x.Id);
        excelFile.Property(x => x.FileName).HasMaxLength(256);
    }
}
