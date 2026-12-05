
using ANQS.COMP019.Web.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Data
{
    public class ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Subject> Subjects { get; set; }

        public DbSet<StudentSubject> StudentSubjects { get; set; }

        public DbSet<Announcement> Announcements { get; set; }

        public DbSet<Calendar> Calendars { get; set; }

        public DbSet<ToDo> ToDos { get; set; }


        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Prevent duplicate student numbers
            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.StudentID)
                .IsUnique();

            // Prevent duplicate subject enrollment
            builder.Entity<StudentSubject>()
                .HasIndex(s => new { s.UserId, s.CourseCode })
                .IsUnique();

            // Prevent duplicate calendar-based tasks for each student
            builder.Entity<ToDo>()
                .HasIndex(t => new { t.UserId, t.CalendarID })
                .IsUnique()
                .HasFilter("[CalendarID] IS NOT NULL");


            // Configure student enrollment relationship
            builder.Entity<StudentSubject>()
                .HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Configure subject enrollment relationship
            builder.Entity<StudentSubject>()
                .HasOne(s => s.Subject)
                .WithMany()
                .HasForeignKey(s => s.CourseCode)
                .OnDelete(DeleteBehavior.NoAction);


            // Configure announcement author relationship
            builder.Entity<Announcement>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Configure optional announcement subject relationship
            builder.Entity<Announcement>()
                .HasOne(a => a.Subject)
                .WithMany()
                .HasForeignKey(a => a.CourseCode)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.NoAction);


            // Configure calendar creator relationship
            builder.Entity<Calendar>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Configure optional calendar subject relationship
            builder.Entity<Calendar>()
                .HasOne(c => c.Subject)
                .WithMany()
                .HasForeignKey(c => c.CourseCode)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.NoAction);


            // Configure ToDo student relationship
            builder.Entity<ToDo>()
                .HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Configure optional ToDo calendar relationship
            // Protect associated student task history
            builder.Entity<ToDo>()
                .HasOne(t => t.Calendar)
                .WithMany()
                .HasForeignKey(t => t.CalendarID)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.ClientNoAction);


            // Store announcement urgency as a string
            builder.Entity<Announcement>()
                .Property(a => a.UrgencyLevel)
                .HasConversion<string>()
                .HasMaxLength(20);

            // Store ToDo status as a string
            builder.Entity<ToDo>()
                .Property(t => t.Status)
                .HasConversion<string>()
                .HasMaxLength(20);
        }
    }
}
