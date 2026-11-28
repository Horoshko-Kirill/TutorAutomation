using Microsoft.EntityFrameworkCore;
using TutorAutomation.Models;

namespace TutorAutomation.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<TutorProfile> TutorProfiles => Set<TutorProfile>();
    public DbSet<TutorReview> TutorReviews => Set<TutorReview>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<TutorSubject> TutorSubjects => Set<TutorSubject>();
    public DbSet<TutorAd> TutorAds => Set<TutorAd>();
    public DbSet<LessonPlan> LessonPlans => Set<LessonPlan>();
    public DbSet<TutorAdPhoto> TutorAdPhotos => Set<TutorAdPhoto>();
    public DbSet<ConnectionRoom> ConnectionRooms => Set<ConnectionRoom>();
    public DbSet<ConnectionRoomUser> ConnectionRoomUsers => Set<ConnectionRoomUser>();
    public DbSet<StudentCard> StudentCards => Set<StudentCard>();
    public DbSet<StudentGrade> StudentGrades => Set<StudentGrade>();
    public DbSet<StudentNote> StudentNotes => Set<StudentNote>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Homework> Homeworks => Set<Homework>();
    public DbSet<HomeworkFile> HomeworkFiles => Set<HomeworkFile>();
    public DbSet<HomeworkSubmission> HomeworkSubmissions => Set<HomeworkSubmission>();
    public DbSet<HomeworkSubmissionFile> HomeworkSubmissionFiles => Set<HomeworkSubmissionFile>();
    public DbSet<RoomLessonPlan> RoomLessonPlans => Set<RoomLessonPlan>();
    public DbSet<LessonTopUp> LessonTopUps => Set<LessonTopUp>();
    public DbSet<RoomLessonBalance> RoomLessonBalances => Set<RoomLessonBalance>();
    public DbSet<ChatConversation> ChatConversations => Set<ChatConversation>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresEnum<ConnectionType>("connection_type");
        modelBuilder.HasPostgresEnum<ConnectionStatus>("connection_status");
        modelBuilder.HasPostgresEnum<NoteVisibility>("note_visibility");
        modelBuilder.HasPostgresEnum<LessonStatus>("lesson_status");
        modelBuilder.HasPostgresEnum<HomeworkStatus>("homework_status");
        modelBuilder.HasPostgresEnum<LessonTopUpStatus>("lesson_top_up_status");
        modelBuilder.HasPostgresEnum<TutorAdStatus>("tutor_ad_status");
        modelBuilder.HasPostgresEnum<LessonFormat>("lesson_format");
        modelBuilder.HasPostgresEnum<NotificationType>("notification_type");
        modelBuilder.HasPostgresEnum<NotificationChannel>("notification_channel");
        modelBuilder.HasPostgresEnum<NotificationDeliveryStatus>("notification_delivery_status");
        
        modelBuilder.Entity<ChatConversation>()
            .HasOne(c => c.User1)
            .WithMany()
            .HasForeignKey(c => c.User1Id)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ChatConversation>()
            .HasOne(c => c.User2)
            .WithMany()
            .HasForeignKey(c => c.User2Id)
            .OnDelete(DeleteBehavior.Restrict);
    }
}