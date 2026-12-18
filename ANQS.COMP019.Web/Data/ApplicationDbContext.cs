using ANQS.COMP019.Web.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Data
{
    public class ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<CourseFolder> CourseFolders => Set<CourseFolder>();

        public DbSet<Subject> Subjects => Set<Subject>();

        public DbSet<StudentSubject> StudentSubjects => Set<StudentSubject>();

        public DbSet<Announcement> Announcements => Set<Announcement>();

        public DbSet<Calendar> Calendars => Set<Calendar>();

        public DbSet<ToDo> ToDos => Set<ToDo>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Prevent duplicate student IDs.
            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.StudentID)
                .IsUnique();

            // Course folders: unique share tokens and unique (SectionName, AcademicYear, Semester).
            builder.Entity<CourseFolder>()
                .HasIndex(f => f.ShareToken)
                .IsUnique();

            builder.Entity<CourseFolder>()
                .HasIndex(f => new { f.SectionName, f.AcademicYear, f.Semester })
                .IsUnique();

            // Subject optional folder relationship (Restrict so non-empty folders cannot be hard-deleted).
            builder.Entity<Subject>()
                .HasOne(s => s.CourseFolder)
                .WithMany(f => f.Subjects)
                .HasForeignKey(s => s.CourseFolderId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            // Composite uniqueness per folder while preserving existing CourseCode PK/FKs.
            builder.Entity<Subject>()
                .HasIndex(s => new { s.CourseFolderId, s.CourseCode })
                .IsUnique()
                .HasFilter("[CourseFolderId] IS NOT NULL");

            // Prevent duplicate enrollment in the same subject.
            builder.Entity<StudentSubject>()
                .HasIndex(s => new { s.UserId, s.CourseCode })
                .IsUnique();

            // Allow only one task per student for each calendar entry.
            // Standalone tasks with a null CalendarID are excluded.
            builder.Entity<ToDo>()
                .HasIndex(t => new { t.UserId, t.CalendarID })
                .IsUnique()
                .HasFilter("[CalendarID] IS NOT NULL");

            // Student enrollment: required user relationship.
            builder.Entity<StudentSubject>()
                .HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Student enrollment: required subject relationship.
            builder.Entity<StudentSubject>()
                .HasOne(s => s.Subject)
                .WithMany()
                .HasForeignKey(s => s.CourseCode)
                .OnDelete(DeleteBehavior.NoAction);

            // Announcement: required author relationship.
            builder.Entity<Announcement>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Announcement: optional subject relationship.
            builder.Entity<Announcement>()
                .HasOne(a => a.Subject)
                .WithMany()
                .HasForeignKey(a => a.CourseCode)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.NoAction);

            // Calendar: required creator relationship.
            builder.Entity<Calendar>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Calendar: optional subject relationship.
            builder.Entity<Calendar>()
                .HasOne(c => c.Subject)
                .WithMany()
                .HasForeignKey(c => c.CourseCode)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.NoAction);

            // ToDo: required student relationship.
            builder.Entity<ToDo>()
                .HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // ToDo: optional calendar relationship.
            // Prevent EF from automatically deleting tasks or clearing
            // their CalendarID when a calendar entry is deleted.
            builder.Entity<ToDo>()
                .HasOne(t => t.Calendar)
                .WithMany()
                .HasForeignKey(t => t.CalendarID)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.ClientNoAction);

            // Store announcement urgency as a string.
            builder.Entity<Announcement>()
                .Property(a => a.UrgencyLevel)
                .HasConversion<string>()
                .HasMaxLength(20);

            // Store task status as a string.
            builder.Entity<ToDo>()
                .Property(t => t.Status)
                .HasConversion<string>()
                .HasMaxLength(20);
        }
    }
}