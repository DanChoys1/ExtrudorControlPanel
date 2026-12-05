using Microsoft.EntityFrameworkCore;

namespace Database
{
    /// <summary>
    /// Отдельный контекст для учётных записей. Не смешиваем его с ExtrusionContext,
    /// чтобы таблица пользователей создавалась/использовалась независимо от данных экструзии.
    /// </summary>
    public class AuthContext : DbContext
    {
        public virtual DbSet<User> Users { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseNpgsql(DbConnectionInfo.GetConnectionString());
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");
                entity.HasKey(e => e.Id);

                entity.HasIndex(e => e.Login).IsUnique();

                entity.Property(e => e.Id)
                    .HasColumnName("id")
                    .UseIdentityAlwaysColumn();

                entity.Property(e => e.Login)
                    .HasColumnName("login")
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(e => e.PasswordHash)
                    .HasColumnName("password_hash")
                    .IsRequired();

                entity.Property(e => e.PasswordSalt)
                    .HasColumnName("password_salt")
                    .IsRequired();

                entity.Property(e => e.Role)
                    .HasColumnName("role")
                    .HasMaxLength(32)
                    .IsRequired()
                    .HasDefaultValue(UserRoles.Trainee);

                entity.Property(e => e.CreatedAt)
                    .HasColumnName("created_at")
                    .IsRequired()
                    .HasDefaultValueSql("now()");
            });
        }
    }
}
