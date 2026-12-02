using Microsoft.EntityFrameworkCore;
using SifreYonetimAPI.Models;

namespace SifreYonetimAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Role> Roles => Set<Role>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Company> Companies => Set<Company>();
        public DbSet<UserCompanyAccess> UserCompanyAccess => Set<UserCompanyAccess>();
        public DbSet<PlatformType> PlatformTypes => Set<PlatformType>();
        public DbSet<Device> Devices => Set<Device>();
        public DbSet<Credential> Credentials => Set<Credential>();
        public DbSet<AccessLog> AccessLogs => Set<AccessLog>();
        public DbSet<CredentialSuggestion> CredentialSuggestions => Set<CredentialSuggestion>();

        public DbSet<CredentialHistory> CredentialHistories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // UserCompanyAccess -> composite primary key (UserId + CompanyId)
            modelBuilder.Entity<UserCompanyAccess>()
                .HasKey(uca => new { uca.UserId, uca.CompanyId });

            modelBuilder.Entity<UserCompanyAccess>()
                .HasOne(uca => uca.User)
                .WithMany(u => u.CompanyAccess)
                .HasForeignKey(uca => uca.UserId);

            modelBuilder.Entity<UserCompanyAccess>()
                .HasOne(uca => uca.Company)
                .WithMany(c => c.UserAccess)
                .HasForeignKey(uca => uca.CompanyId);

            // Ayni email ile iki kullanici olmasin
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // AccessLog'un primary key'i LogId (EF Core'un varsayilan
            // "AccessLogId" veya "Id" kurali disinda oldugu icin acikca belirtiyoruz)
            modelBuilder.Entity<AccessLog>()
                .HasKey(a => a.LogId);

            // CredentialSuggestion'in primary key'i SuggestionId 
            modelBuilder.Entity<CredentialSuggestion>()
    .HasKey(cs => cs.SuggestionId);

            // CredentialHistory
            modelBuilder.Entity<CredentialHistory>()
                .HasKey(ch => ch.CredentialHistoryId);

            modelBuilder.Entity<CredentialHistory>()
                .HasOne(ch => ch.Credential)
                .WithMany()
                .HasForeignKey(ch => ch.CredentialId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}