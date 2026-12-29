using HRAEducationPortal.Data;
using HRAEducationPortal.Models;
using HRAEducationPortal.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace HRAEducationPortal;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection tapilmadi. appsettings.json faylinda ConnectionStrings bolmesini yoxlayin.");

        builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
        builder.Services
            .AddControllersWithViews()
            .AddViewLocalization()
            .AddDataAnnotationsLocalization(options =>
            {
                options.DataAnnotationLocalizerProvider = (_, factory) =>
                    factory.Create(typeof(SharedResource));
            });

        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        builder.Services.AddIdentity<AppUser, IdentityRole<Guid>>(options =>
            {
                options.Password.RequiredLength = 6;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
        });

        var app = builder.Build();

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            try
            {
                await db.Database.MigrateAsync();
                await EnsureTaskDeadlineColumnAsync(db);
                await EnsureStudentWeekPlanAccessTableAsync(db);
            }
            catch (InvalidOperationException ex) when (
                ex.Message.Contains("No migrations were found", StringComparison.OrdinalIgnoreCase) ||
                ex.Message.Contains("Unable to resolve service for type", StringComparison.OrdinalIgnoreCase))
            {
                if (await IdentityTablesMissingAsync(db))
                {
                    await db.Database.EnsureDeletedAsync();
                }
                await db.Database.EnsureCreatedAsync();
            }
        }

        await IdentitySeed.SeedAsync(app.Services);
        app.Run();
    }

    private static async Task EnsureTaskDeadlineColumnAsync(ApplicationDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            IF NOT EXISTS (
                SELECT 1 FROM sys.columns
                WHERE object_id = OBJECT_ID(N'DayModules') AND name = N'TaskDeadlineUtc')
            BEGIN
                ALTER TABLE [DayModules] ADD [TaskDeadlineUtc] datetime2 NULL;
            END
            IF NOT EXISTS (
                SELECT 1 FROM [__EFMigrationsHistory]
                WHERE [MigrationId] = N'20260604140000_TaskDeadlineOnDayModule')
            BEGIN
                INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
                VALUES (N'20260604140000_TaskDeadlineOnDayModule', N'10.0.0');
            END
            """);
    }

    private static async Task EnsureStudentWeekPlanAccessTableAsync(ApplicationDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'StudentWeekPlanAccess', N'U') IS NULL
            BEGIN
                CREATE TABLE [StudentWeekPlanAccess] (
                    [Id] uniqueidentifier NOT NULL,
                    [StudentId] uniqueidentifier NOT NULL,
                    [WeekPlanId] uniqueidentifier NOT NULL,
                    [GrantedAtUtc] datetime2 NOT NULL,
                    CONSTRAINT [PK_StudentWeekPlanAccess] PRIMARY KEY ([Id]),
                    CONSTRAINT [FK_StudentWeekPlanAccess_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]),
                    CONSTRAINT [FK_StudentWeekPlanAccess_WeekPlans_WeekPlanId] FOREIGN KEY ([WeekPlanId]) REFERENCES [WeekPlans] ([Id])
                );
                CREATE UNIQUE INDEX [IX_StudentWeekPlanAccess_StudentId_WeekPlanId] ON [StudentWeekPlanAccess] ([StudentId], [WeekPlanId]);
                CREATE INDEX [IX_StudentWeekPlanAccess_WeekPlanId] ON [StudentWeekPlanAccess] ([WeekPlanId]);
            END
            IF NOT EXISTS (
                SELECT 1 FROM [__EFMigrationsHistory]
                WHERE [MigrationId] = N'20260628150000_StudentWeekPlanAccess')
            BEGIN
                INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
                VALUES (N'20260628150000_StudentWeekPlanAccess', N'10.0.0');
            END
            """);
    }

    private static async Task<bool> IdentityTablesMissingAsync(ApplicationDbContext db)
    {
        await using var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(1)
            FROM INFORMATION_SCHEMA.TABLES
            WHERE TABLE_NAME IN ('AspNetUsers', 'AspNetRoles', 'AspNetUserRoles');
            """;

        var count = Convert.ToInt32(await command.ExecuteScalarAsync());
        return count < 3;
    }
}
