namespace ANQS.COMP019.Web.Models;

/// <summary>
/// Single shared mock source of truth for section announcements across Dashboard (HomeController),
/// Announcements Board (AnnouncementsController), and the sidebar badge (UserShell).
/// TODO (backend handoff): replace with an injected IAnnouncementService / KokuDb query backed by
/// ApplicationDbContext.Announcements (filtering AnnouncementExpiration == null || AnnouncementExpiration > now
/// for active feeds and enforcing RBAC server-side: Admin manages all; Officer manages own posts only).
/// </summary>
public static class AnnouncementSeedStore
{
    private static readonly TimeSpan ManilaOffset = TimeSpan.FromHours(8);

    private static DateTimeOffset Dec(int day, int hour, int minute) =>
        new(2026, 12, day, hour, minute, 0, ManilaOffset);

    private static DateTimeOffset LocalAt(DateTimeOffset anchor, int addDays, int hour, int minute)
    {
        var d = anchor.AddDays(addDays);
        return new DateTimeOffset(d.Year, d.Month, d.Day, hour, minute, 0, anchor.Offset);
    }

    /// <summary>Returns all seeded announcements (active + expired) anchored to <paramref name="now"/>.</summary>
    public static List<AnnouncementBoardItem> GetAll(DateTimeOffset now)
    {
        var soonExpiry = now.AddHours(14);
        soonExpiry = new DateTimeOffset(soonExpiry.Year, soonExpiry.Month, soonExpiry.Day, soonExpiry.Hour, 0, 0, now.Offset);

        return new()
        {
            new AnnouncementBoardItem
            {
                Id = 1,
                Title = "Final Exam Week Schedule Released",
                Body = "The official final examination schedule for BSCS 2-5 is now available.\n\n" +
                       "Please check your assigned room and time slot for each subject and arrive at least 20 minutes early. " +
                       "Bring your school ID, a black or blue pen, and a valid exam permit. Students without permits will not be admitted to the room.\n\n" +
                       "Any conflicts in your schedule must be reported to the section officers before December 20.",
                Tag = "General",
                IsPinned = true,
                IsUrgent = true,
                AuthorName = "Kavin Klien Quinto",
                AuthorRole = "Admin",
                PostedAt = Dec(17, 16, 30),
                ExpiresAt = LocalAt(now, 3, 17, 0)
            },
            new AnnouncementBoardItem
            {
                Id = 2,
                Title = "ANQS Project Demo Sign-up Is Open",
                Body = "Groups may now reserve a 15-minute demo slot for the COMP 019 Applications Development capstone project. " +
                       "Sign-ups close on December 19 at 5:00 PM. Slots are first come, first served, so coordinate with your group before reserving.",
                Tag = "COMP 019",
                IsPinned = true,
                IsUrgent = false,
                AuthorName = "Maria Santos",
                AuthorRole = "Officer",
                PostedAt = Dec(16, 10, 5),
                ExpiresAt = soonExpiry
            },
            new AnnouncementBoardItem
            {
                Id = 3,
                Title = "Quiz 4 Moved to December 21",
                Body = "Due to the adjusted calendar, Quiz 4 in Linear Algebra with Simulation Software will now be held on Monday, December 21, during the regular class hour. " +
                       "Coverage remains eigenvalues, eigenvectors, and matrix simulations.",
                Tag = "MATH 018",
                IsPinned = false,
                IsUrgent = true,
                AuthorName = "John Reyes",
                AuthorRole = "Officer",
                PostedAt = Dec(18, 8, 15),
                ExpiresAt = LocalAt(now, 4, 23, 59)
            },
            new AnnouncementBoardItem
            {
                Id = 4,
                Title = "Discrete Structures 2 Problem Set Reminders",
                Body = "Reminder that all pending Discrete Structures 2 problem sets must be uploaded to the class portal before the class period on December 22.\n\n" +
                       "Make sure your file names follow the format LastName_PSNumber.pdf and include complete proofs for graph theory and trees. Late submissions will be deducted 10% per day.\n\n" +
                       "If you have technical issues with the portal, message an officer with a screenshot so we can relay it to the instructor.",
                Tag = "COMP 005",
                IsPinned = false,
                IsUrgent = false,
                AuthorName = "Maria Santos",
                AuthorRole = "Officer",
                PostedAt = Dec(15, 14, 20)
            },
            new AnnouncementBoardItem
            {
                Id = 5,
                Title = "Ethics/Etika Reflection Paper Deadline",
                Body = "The final reflection paper for Ethics/Etika is due on December 23. Submit a PDF copy through the class portal with proper citations.",
                Tag = "GEED 008",
                IsPinned = false,
                IsUrgent = false,
                AuthorName = "John Reyes",
                AuthorRole = "Officer",
                PostedAt = Dec(14, 9, 40)
            },
            new AnnouncementBoardItem
            {
                Id = 6,
                Title = "PATHFIT 003 Practical Assessment Attire",
                Body = "For the final practical assessment in Physical Activity Towards Health and Fitness 3, wear the complete PE uniform and rubber shoes. Bring a water bottle and a small towel.",
                Tag = "PATHFIT 003",
                IsPinned = false,
                IsUrgent = false,
                AuthorName = "Maria Santos",
                AuthorRole = "Officer",
                PostedAt = Dec(12, 17, 10)
            },
            new AnnouncementBoardItem
            {
                Id = 7,
                Title = "Consultation Hours Before Finals",
                Body = "Logic Design & Digital Computer Circuits consultation hours are extended this week.\n\n" +
                       "Mon, Dec 14 to Fri, Dec 18: 1:00 PM to 4:00 PM at the CCIS faculty room. Bring your questions on Karnaugh maps, combinational circuits, and sequential flip-flops. " +
                       "Please list your topics in advance so the instructor can prepare examples.\n\n" +
                       "Walk-ins are accepted only if there are open slots.",
                Tag = "COSC 201",
                IsPinned = false,
                IsUrgent = false,
                AuthorName = "Kavin Klien Quinto",
                AuthorRole = "Admin",
                PostedAt = Dec(11, 11, 0)
            },
            new AnnouncementBoardItem
            {
                Id = 8,
                Title = "Data Structures & Algorithms Repository Checklist",
                Body = "Before final submission for Data Structures & Algorithms, make sure your repository includes a README, setup instructions, Big-O complexity notes, and a short list of team contributions.",
                Tag = "COMP 006",
                IsPinned = false,
                IsUrgent = false,
                AuthorName = "John Reyes",
                AuthorRole = "Officer",
                PostedAt = Dec(9, 15, 45)
            },
            new AnnouncementBoardItem
            {
                Id = 9,
                Title = "Room Change for COMP 009 Practical",
                Body = "The COMP 009 practical on Thursday is moved from Lab 2 to Lab 4. Please proceed directly to Lab 4 and log in with your section account.",
                Tag = "COMP 009",
                IsPinned = false,
                IsUrgent = true,
                AuthorName = "Maria Santos",
                AuthorRole = "Officer",
                PostedAt = Dec(8, 7, 50)
            },
            new AnnouncementBoardItem
            {
                Id = 10,
                Title = "Christmas Break and Section Get-Together",
                Body = "Thank you for a great semester, BSCS 2-5! We are planning a small get-together after the last exam. " +
                       "Watch this board for the venue and contribution details. Classes resume in January once the new calendar is released.",
                Tag = "General",
                IsPinned = false,
                IsUrgent = false,
                AuthorName = "Kavin Klien Quinto",
                AuthorRole = "Admin",
                PostedAt = Dec(5, 13, 25)
            },
            new AnnouncementBoardItem
            {
                Id = 11,
                Title = "Midterm Grade Consultation Window",
                Body = "Logic Design & Digital Computer Circuits midterm grade verification and consultation slots closed earlier this week. Reach out directly to your subject instructor for late concerns.",
                Tag = "COSC 201",
                IsPinned = false,
                IsUrgent = false,
                AuthorName = "Kavin Klien Quinto",
                AuthorRole = "Admin",
                PostedAt = Dec(4, 10, 0),
                ExpiresAt = LocalAt(now, -2, 17, 0)
            },
            new AnnouncementBoardItem
            {
                Id = 12,
                Title = "Section Merch Pre-Order Form Closing",
                Body = "The batch 1 section lanyard and shirt pre-order form has closed. Watch out for batch 2 announcements after final exams.",
                Tag = "General",
                IsPinned = false,
                IsUrgent = false,
                AuthorName = "Maria Santos",
                AuthorRole = "Officer",
                PostedAt = Dec(2, 18, 30),
                ExpiresAt = now.AddHours(-8)
            }
        };
    }

    /// <summary>Returns only active (non-expired) announcements, ordered pinned-first then newest.</summary>
    public static List<AnnouncementBoardItem> GetActive(DateTimeOffset now) =>
        GetAll(now)
            .Where(i => !i.IsExpired(now))
            .OrderByDescending(i => i.IsPinned)
            .ThenByDescending(i => i.PostedAt)
            .ToList();

    /// <summary>Returns active posts for Students, or all posts (including expired) for Admin/Officer.</summary>
    public static List<AnnouncementBoardItem> GetForRole(UserRole role, DateTimeOffset now) =>
        role is UserRole.Admin or UserRole.Officer
            ? GetAll(now)
            : GetActive(now);

    /// <summary>Live count of active (non-expired) announcements for the sidebar badge.</summary>
    public static int GetActiveCount(DateTimeOffset now) =>
        GetAll(now).Count(i => !i.IsExpired(now));
}
