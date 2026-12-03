using ANQS.COMP019.Web.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Subject> Subjects => Set<Subject>();
        public DbSet<StudentSubject> StudentSubjects => Set<StudentSubject>();
        public DbSet<Announcement> Announcements => Set<Announcement>();
        public DbSet<Calendar> Calendars => Set<Calendar>();
        public DbSet<ToDo> ToDos => Set<ToDo>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.StudentID)
                .IsUnique()
                .HasFilter("[StudentID] <> ''");

            builder.Entity<StudentSubject>()
                .HasIndex(ss => new { ss.UserId, ss.CourseCode })
                .IsUnique();

            builder.Entity<ToDo>()
                .HasIndex(t => new { t.UserId, t.CalendarID })
                .IsUnique();

            builder.Entity<Announcement>(entity =>
            {
                entity.HasOne(a => a.User)
                    .WithMany()
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Subject)
                    .WithMany()
                    .HasForeignKey(a => a.CourseCode)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Calendar>(entity =>
            {
                entity.HasOne(c => c.User)
                    .WithMany()
                    .HasForeignKey(c => c.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(c => c.Subject)
                    .WithMany()
                    .HasForeignKey(c => c.CourseCode)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<ToDo>(entity =>
            {
                entity.HasOne(t => t.User)
                    .WithMany()
                    .HasForeignKey(t => t.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(t => t.Calendar)
                    .WithMany()
                    .HasForeignKey(t => t.CalendarID)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<StudentSubject>(entity =>
            {
                entity.HasOne(ss => ss.User)
                    .WithMany()
                    .HasForeignKey(ss => ss.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(ss => ss.Subject)
                    .WithMany()
                    .HasForeignKey(ss => ss.CourseCode)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
