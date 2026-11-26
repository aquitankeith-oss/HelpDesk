using HelpDesk.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
{
    // MySQL 8.0.13+ expression default. UTC keeps every stored time consistent.
    private const string UtcNowSql = "(UTC_TIMESTAMP(6))";

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<TechnicianProfile> TechnicianProfiles => Set<TechnicianProfile>();
    public DbSet<TicketCategory> TicketCategories => Set<TicketCategory>();
    public DbSet<TicketPriority> TicketPriorities => Set<TicketPriority>();
    public DbSet<TicketStatus> TicketStatuses => Set<TicketStatus>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<TicketAssignment> TicketAssignments => Set<TicketAssignment>();
    public DbSet<TicketUpdate> TicketUpdates => Set<TicketUpdate>();
    public DbSet<TicketFeedback> TicketFeedbacks => Set<TicketFeedback>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    public DbSet<TicketResolution> TicketResolutions => Set<TicketResolution>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureIdentity(builder);
        ConfigureDefaults(builder);
        ConfigureConstraints(builder);
        ConfigureDeleteBehavior(builder);
        SeedReferenceData(builder);
    }

    // Rename Identity tables and match the approved column sizes and index names.
    private static void ConfigureIdentity(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(b =>
        {
            b.ToTable("Users");
            b.Property(u => u.UserName).HasMaxLength(150).IsRequired();
            b.Property(u => u.NormalizedUserName).HasMaxLength(150).IsRequired();
            b.Property(u => u.Email).HasMaxLength(150).IsRequired();
            b.Property(u => u.NormalizedEmail).HasMaxLength(150).IsRequired();
            b.Property(u => u.PasswordHash).HasMaxLength(255);
            b.Property(u => u.SecurityStamp).HasMaxLength(64);
            b.Property(u => u.ConcurrencyStamp).HasMaxLength(64);
            b.Property(u => u.PhoneNumber).HasMaxLength(30);

            b.HasIndex(u => u.NormalizedUserName).HasDatabaseName("UQ_Users_NormalizedUserName").IsUnique();
            b.HasIndex(u => u.NormalizedEmail).HasDatabaseName("UQ_Users_NormalizedEmail").IsUnique();
        });

        builder.Entity<ApplicationRole>(b =>
        {
            b.ToTable("Roles");
            b.Property(r => r.Name).HasMaxLength(50).IsRequired();
            b.Property(r => r.NormalizedName).HasMaxLength(50).IsRequired();
            b.Property(r => r.ConcurrencyStamp).HasMaxLength(64);

            b.HasIndex(r => r.NormalizedName).HasDatabaseName("UQ_Roles_NormalizedName").IsUnique();
        });

        builder.Entity<IdentityUserRole<int>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<int>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<int>>().ToTable("UserLogins");
        builder.Entity<IdentityUserToken<int>>().ToTable("UserTokens");
        builder.Entity<IdentityRoleClaim<int>>().ToTable("RoleClaims");
    }

    // Database-side defaults from the approved schema.
    private static void ConfigureDefaults(ModelBuilder builder)
    {
        builder.Entity<Department>().Property(d => d.IsActive).HasDefaultValue(true);
        builder.Entity<TicketCategory>().Property(c => c.IsActive).HasDefaultValue(true);

        builder.Entity<ApplicationUser>(b =>
        {
            b.Property(u => u.IsActive).HasDefaultValue(true);
            b.Property(u => u.CreatedAt).HasDefaultValueSql(UtcNowSql);
        });

        builder.Entity<TechnicianProfile>(b =>
        {
            b.Property(t => t.IsAvailable).HasDefaultValue(true);
            b.Property(t => t.CreatedAt).HasDefaultValueSql(UtcNowSql);
        });

        builder.Entity<SupportTicket>(b =>
        {
            b.Property(t => t.StatusId).HasDefaultValue(TicketStatusIds.New);
            b.Property(t => t.CreatedAt).HasDefaultValueSql(UtcNowSql);
            b.Property(t => t.IsDeleted).HasDefaultValue(false);
        });

        builder.Entity<TicketAssignment>().Property(a => a.AssignedAt).HasDefaultValueSql(UtcNowSql);
        builder.Entity<TicketUpdate>().Property(u => u.CreatedAt).HasDefaultValueSql(UtcNowSql);
        builder.Entity<TicketFeedback>().Property(f => f.SubmittedAt).HasDefaultValueSql(UtcNowSql);

        builder.Entity<ContactMessage>(b =>
        {
            b.Property(m => m.SubmittedAt).HasDefaultValueSql(UtcNowSql);
            b.Property(m => m.IsRead).HasDefaultValue(false);
        });
    }

    // CHECK constraints and the generated column from the approved schema.
    private static void ConfigureConstraints(ModelBuilder builder)
    {
        builder.Entity<TicketPriority>().ToTable("TicketPriorities", t =>
            t.HasCheckConstraint("CK_TicketPriorities_Target", "`ResolutionTargetHours` > 0"));

        builder.Entity<SupportTicket>().ToTable("SupportTickets", t =>
        {
            t.HasCheckConstraint("CK_Tickets_SoftDelete",
                "`IsDeleted` = 0 OR `DeletedAt` IS NOT NULL");
            t.HasCheckConstraint("CK_Tickets_Dates",
                "(`ResolvedAt` IS NULL OR `ResolvedAt` >= `CreatedAt`) AND (`ClosedAt` IS NULL OR `ClosedAt` >= `CreatedAt`)");
        });

        builder.Entity<TicketAssignment>(b =>
        {
            // Equals TicketId only while the assignment is active, otherwise NULL.
            // The unique index on it (declared on the class) allows one active assignment per ticket.
            b.Property(a => a.ActiveTicketId)
                .HasComputedColumnSql("IF(`UnassignedAt` IS NULL, `TicketId`, NULL)", stored: true);

            b.ToTable("TicketAssignments", t =>
                t.HasCheckConstraint("CK_Assignments_Dates",
                    "`UnassignedAt` IS NULL OR `UnassignedAt` >= `AssignedAt`"));
        });

        builder.Entity<TicketUpdate>().ToTable("TicketUpdates", t =>
        {
            t.HasCheckConstraint("CK_Updates_Type", "`UpdateType` BETWEEN 1 AND 7");
            t.HasCheckConstraint("CK_Updates_StatusPair",
                "(`OldStatusId` IS NULL AND `NewStatusId` IS NULL) OR (`OldStatusId` IS NOT NULL AND `NewStatusId` IS NOT NULL AND `OldStatusId` <> `NewStatusId`)");
            t.HasCheckConstraint("CK_Updates_HasContent",
                "`Message` IS NOT NULL OR `NewStatusId` IS NOT NULL");
        });

        builder.Entity<TicketFeedback>().ToTable("TicketFeedback", t =>
            t.HasCheckConstraint("CK_Feedback_Rating", "`Rating` BETWEEN 1 AND 5"));

        builder.Entity<TicketResolution>(b =>
        {
            b.HasOne(r => r.Update)
                .WithOne(u => u.ResolutionDetail)
                .HasForeignKey<TicketResolution>(r => r.UpdateId);
        });
    }

    // EF defaults required relationships to CASCADE. Our history must never vanish,
    // so every foreign key on our own entities becomes RESTRICT.
    // Identity's join tables (UserRoles and so on) keep their normal cascade.
    private static void ConfigureDeleteBehavior(ModelBuilder builder)
    {
        var domainNamespace = typeof(SupportTicket).Namespace;

        foreach (var foreignKey in builder.Model.GetEntityTypes()
                     .Where(e => e.ClrType.Namespace == domainNamespace)
                     .SelectMany(e => e.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    // Reference data. Demo users are created separately (DbSeeder) because passwords must be hashed by Identity.
    private static void SeedReferenceData(ModelBuilder builder)
    {
        builder.Entity<ApplicationRole>().HasData(
            new ApplicationRole { Id = 1, Name = RoleNames.Employee, NormalizedName = "EMPLOYEE", ConcurrencyStamp = "a1f0c3d2-0001-4a5b-9c11-000000000001", Description = "Submits and tracks own tickets" },
            new ApplicationRole { Id = 2, Name = RoleNames.Technician, NormalizedName = "TECHNICIAN", ConcurrencyStamp = "a1f0c3d2-0002-4a5b-9c11-000000000002", Description = "Works assigned tickets" },
            new ApplicationRole { Id = 3, Name = RoleNames.Administrator, NormalizedName = "ADMINISTRATOR", ConcurrencyStamp = "a1f0c3d2-0003-4a5b-9c11-000000000003", Description = "Manages users, reference data, all tickets" });

        builder.Entity<Department>().HasData(
            new Department { DepartmentId = 1, Name = "IT Support", Description = "Technicians and administrators", IsActive = true },
            new Department { DepartmentId = 2, Name = "Human Resources", IsActive = true },
            new Department { DepartmentId = 3, Name = "Finance", IsActive = true },
            new Department { DepartmentId = 4, Name = "Sales", IsActive = true });

        builder.Entity<TicketCategory>().HasData(
            new TicketCategory { CategoryId = 1, Name = "Hardware", Description = "Laptops, desktops, monitors", IsActive = true },
            new TicketCategory { CategoryId = 2, Name = "Software", Description = "Applications and installs", IsActive = true },
            new TicketCategory { CategoryId = 3, Name = "Network and Internet", Description = "Wi-Fi, VPN, connectivity", IsActive = true },
            new TicketCategory { CategoryId = 4, Name = "Account and Access", Description = "Passwords, permissions", IsActive = true },
            new TicketCategory { CategoryId = 5, Name = "Email", Description = "Mailbox and Outlook problems", IsActive = true },
            new TicketCategory { CategoryId = 6, Name = "Printers and Peripherals", IsActive = true },
            new TicketCategory { CategoryId = 7, Name = "Other", IsActive = true });

        builder.Entity<TicketPriority>().HasData(
            new TicketPriority { PriorityId = PriorityIds.Critical, Name = "Critical", Level = 1, ResolutionTargetHours = 4 },
            new TicketPriority { PriorityId = PriorityIds.High, Name = "High", Level = 2, ResolutionTargetHours = 8 },
            new TicketPriority { PriorityId = PriorityIds.Medium, Name = "Medium", Level = 3, ResolutionTargetHours = 24 },
            new TicketPriority { PriorityId = PriorityIds.Low, Name = "Low", Level = 4, ResolutionTargetHours = 72 });

        builder.Entity<TicketStatus>().HasData(
            new TicketStatus { StatusId = TicketStatusIds.New, Name = "New", SortOrder = 1, IsFinal = false },
            new TicketStatus { StatusId = TicketStatusIds.InProgress, Name = "In Progress", SortOrder = 2, IsFinal = false },
            new TicketStatus { StatusId = TicketStatusIds.WaitingForUser, Name = "Waiting for User", SortOrder = 3, IsFinal = false },
            new TicketStatus { StatusId = TicketStatusIds.Resolved, Name = "Resolved", SortOrder = 4, IsFinal = false },
            new TicketStatus { StatusId = TicketStatusIds.Closed, Name = "Closed", SortOrder = 5, IsFinal = true },
            new TicketStatus { StatusId = TicketStatusIds.Cancelled, Name = "Cancelled", SortOrder = 6, IsFinal = true });
    }
}