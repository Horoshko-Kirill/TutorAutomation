using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TutorAutomation.Models;

[Table("users")]
public class User
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("email")] public string Email { get; set; } = string.Empty;
    [Column("password_hash")] public string PasswordHash { get; set; } = string.Empty;
    [Column("first_name")] public string FirstName { get; set; } = string.Empty;
    [Column("last_name")] public string? LastName { get; set; }
    [Column("middle_name")] public string? MiddleName { get; set; }
    [Column("phone")] public string? Phone { get; set; }
    [Column("avatar_url")] public string? AvatarUrl { get; set; }
    [Column("timezone")] public string Timezone { get; set; } = "Europe/Minsk";
    [Column("is_email_verified")] public bool IsEmailVerified { get; set; }
    [Column("is_active")] public bool IsActive { get; set; } = true;
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    public TutorProfile? TutorProfile { get; set; }
    public ICollection<ConnectionRoomUser> RoomMemberships { get; set; } = new List<ConnectionRoomUser>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    [NotMapped]
    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
}

[Table("tutor_profiles")]
public class TutorProfile
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("bio")] public string? Bio { get; set; }
    [Column("experience_years")] public short? ExperienceYears { get; set; }
    [Column("education")] public string? Education { get; set; }
    [Column("methodology")] public string? Methodology { get; set; }
    [Column("is_published")] public bool IsPublished { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    [ForeignKey(nameof(UserId))] public User User { get; set; } = null!;
    public ICollection<TutorSubject> TutorSubjects { get; set; } = new List<TutorSubject>();
    public ICollection<TutorAd> TutorAds { get; set; } = new List<TutorAd>();
    public ICollection<TutorReview> Reviews { get; set; } = new List<TutorReview>();
}

[Table("tutor_reviews")]
public class TutorReview
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("tutor_profile_id")] public Guid TutorProfileId { get; set; }
    [Column("author_id")] public Guid AuthorId { get; set; }
    [Column("rating")] public short Rating { get; set; }
    [Column("text")] public string? Text { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    [ForeignKey(nameof(TutorProfileId))] public TutorProfile TutorProfile { get; set; } = null!;
    [ForeignKey(nameof(AuthorId))] public User Author { get; set; } = null!;
}

[Table("refresh_tokens")]
public class RefreshToken
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("token_hash")] public string TokenHash { get; set; } = string.Empty;
    [Column("expires_at")] public DateTime ExpiresAt { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("revoked_at")] public DateTime? RevokedAt { get; set; }

    [ForeignKey(nameof(UserId))] public User User { get; set; } = null!;
}

[Table("subjects")]
public class Subject
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("name")] public string Name { get; set; } = string.Empty;
    [Column("created_at")] public DateTime CreatedAt { get; set; }
}

[Table("tutor_subjects")]
public class TutorSubject
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("tutor_profile_id")] public Guid TutorProfileId { get; set; }
    [Column("subject_id")] public Guid SubjectId { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(TutorProfileId))] public TutorProfile TutorProfile { get; set; } = null!;
    [ForeignKey(nameof(SubjectId))] public Subject Subject { get; set; } = null!;
}

[Table("tutor_ads")]
public class TutorAd
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("tutor_profile_id")] public Guid TutorProfileId { get; set; }
    [Column("tutor_subject_id")] public Guid TutorSubjectId { get; set; }
    [Column("title")] public string Title { get; set; } = string.Empty;
    [Column("description")] public string Description { get; set; } = string.Empty;
    [Column("lesson_format")] public LessonFormat LessonFormat { get; set; }
    [Column("city")] public string? City { get; set; }
    [Column("status")] public TutorAdStatus Status { get; set; } = TutorAdStatus.published;
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }
    [Column("published_at")] public DateTime? PublishedAt { get; set; }

    [ForeignKey(nameof(TutorProfileId))] public TutorProfile TutorProfile { get; set; } = null!;
    [ForeignKey(nameof(TutorSubjectId))] public TutorSubject TutorSubject { get; set; } = null!;
    public ICollection<LessonPlan> LessonPlans { get; set; } = new List<LessonPlan>();
    public ICollection<TutorAdPhoto> Photos { get; set; } = new List<TutorAdPhoto>();
}

[Table("lesson_plans")]
public class LessonPlan
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("tutor_ad_id")] public Guid TutorAdId { get; set; }
    [Column("name")] public string Name { get; set; } = string.Empty;
    [Column("lessons_count")] public int LessonsCount { get; set; }
    [Column("price")] public decimal Price { get; set; }
    [Column("currency")] public string Currency { get; set; } = "BYN";
    [Column("is_active")] public bool IsActive { get; set; } = true;
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    [ForeignKey(nameof(TutorAdId))] public TutorAd TutorAd { get; set; } = null!;
}

[Table("tutor_ad_photos")]
public class TutorAdPhoto
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("tutor_ad_id")] public Guid TutorAdId { get; set; }
    [Column("file_url")] public string FileUrl { get; set; } = string.Empty;
    [Column("sort_order")] public int SortOrder { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(TutorAdId))] public TutorAd TutorAd { get; set; } = null!;
}

[Table("connection_rooms")]
public class ConnectionRoom
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("tutor_subject_id")] public Guid TutorSubjectId { get; set; }
    [Column("initiator_id")] public Guid InitiatorId { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("archived_at")] public DateTime? ArchivedAt { get; set; }

    [ForeignKey(nameof(TutorSubjectId))] public TutorSubject TutorSubject { get; set; } = null!;
    [ForeignKey(nameof(InitiatorId))] public User Initiator { get; set; } = null!;
    public ICollection<ConnectionRoomUser> Users { get; set; } = new List<ConnectionRoomUser>();
    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
    public RoomLessonBalance? Balance { get; set; }
    public ICollection<RoomLessonPlan> RoomLessonPlans { get; set; } = new List<RoomLessonPlan>();
    public ICollection<LessonTopUp> TopUps { get; set; } = new List<LessonTopUp>();
}

[Table("connection_room_users")]
public class ConnectionRoomUser
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("connection_room_id")] public Guid ConnectionRoomId { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("connection_type")] public ConnectionType ConnectionType { get; set; }
    [Column("status")] public ConnectionStatus Status { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("responded_at")] public DateTime? RespondedAt { get; set; }

    [ForeignKey(nameof(ConnectionRoomId))] public ConnectionRoom ConnectionRoom { get; set; } = null!;
    [ForeignKey(nameof(UserId))] public User User { get; set; } = null!;
    public StudentCard? StudentCard { get; set; }
}

[Table("student_cards")]
public class StudentCard
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("student_connection_id")] public Guid StudentConnectionId { get; set; }
    [Column("goals")] public string? Goals { get; set; }
    [Column("current_level")] public string? CurrentLevel { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    [ForeignKey(nameof(StudentConnectionId))] public ConnectionRoomUser StudentConnection { get; set; } = null!;
    public ICollection<StudentGrade> Grades { get; set; } = new List<StudentGrade>();
    public ICollection<StudentNote> Notes { get; set; } = new List<StudentNote>();
}

[Table("student_grades")]
public class StudentGrade
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("student_card_id")] public Guid StudentCardId { get; set; }
    [Column("grade")] public short Grade { get; set; }
    [Column("graded_at")] public DateTime GradedAt { get; set; }
    [Column("comment")] public string? Comment { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(StudentCardId))] public StudentCard StudentCard { get; set; } = null!;
}

[Table("student_notes")]
public class StudentNote
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("student_card_id")] public Guid StudentCardId { get; set; }
    [Column("tutor_id")] public Guid TutorId { get; set; }
    [Column("visibility")] public NoteVisibility Visibility { get; set; }
    [Column("text")] public string Text { get; set; } = string.Empty;
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    [ForeignKey(nameof(StudentCardId))] public StudentCard StudentCard { get; set; } = null!;
    [ForeignKey(nameof(TutorId))] public User Tutor { get; set; } = null!;
}

[Table("lessons")]
public class Lesson
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("connection_room_id")] public Guid ConnectionRoomId { get; set; }
    [Column("status")] public LessonStatus Status { get; set; } = LessonStatus.scheduled;
    [Column("starts_at")] public DateTime StartsAt { get; set; }
    [Column("ends_at")] public DateTime EndsAt { get; set; }
    [Column("topic")] public string? Topic { get; set; }
    [Column("online_url")] public string? OnlineUrl { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    [ForeignKey(nameof(ConnectionRoomId))] public ConnectionRoom ConnectionRoom { get; set; } = null!;
    public ICollection<Homework> Homeworks { get; set; } = new List<Homework>();
}

[Table("homeworks")]
public class Homework
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("lesson_id")] public Guid LessonId { get; set; }
    [Column("title")] public string Title { get; set; } = string.Empty;
    [Column("description")] public string? Description { get; set; }
    [Column("deadline")] public DateTime? Deadline { get; set; }
    [Column("status")] public HomeworkStatus Status { get; set; } = HomeworkStatus.assigned;
    [Column("grade")] public short? Grade { get; set; }
    [Column("review_comment")] public string? ReviewComment { get; set; }
    [Column("reviewed_at")] public DateTime? ReviewedAt { get; set; }
    [Column("reviewer_id")] public Guid? ReviewerId { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    [ForeignKey(nameof(LessonId))] public Lesson Lesson { get; set; } = null!;
    [ForeignKey(nameof(ReviewerId))] public User? Reviewer { get; set; }
    public ICollection<HomeworkFile> Files { get; set; } = new List<HomeworkFile>();
    public ICollection<HomeworkSubmission> Submissions { get; set; } = new List<HomeworkSubmission>();
}

[Table("homework_files")]
public class HomeworkFile
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("homework_id")] public Guid HomeworkId { get; set; }
    [Column("file_name")] public string FileName { get; set; } = string.Empty;
    [Column("file_url")] public string FileUrl { get; set; } = string.Empty;
    [Column("file_size")] public long? FileSize { get; set; }
    [Column("mime_type")] public string? MimeType { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(HomeworkId))] public Homework Homework { get; set; } = null!;
}

[Table("homework_submissions")]
public class HomeworkSubmission
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("homework_id")] public Guid HomeworkId { get; set; }
    [Column("student_id")] public Guid StudentId { get; set; }
    [Column("text")] public string? Text { get; set; }
    [Column("submitted_at")] public DateTime SubmittedAt { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    [ForeignKey(nameof(HomeworkId))] public Homework Homework { get; set; } = null!;
    [ForeignKey(nameof(StudentId))] public User Student { get; set; } = null!;
    public ICollection<HomeworkSubmissionFile> Files { get; set; } = new List<HomeworkSubmissionFile>();
}

[Table("homework_submission_files")]
public class HomeworkSubmissionFile
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("submission_id")] public Guid SubmissionId { get; set; }
    [Column("file_name")] public string FileName { get; set; } = string.Empty;
    [Column("file_url")] public string FileUrl { get; set; } = string.Empty;
    [Column("file_size")] public long? FileSize { get; set; }
    [Column("mime_type")] public string? MimeType { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(SubmissionId))] public HomeworkSubmission Submission { get; set; } = null!;
}

[Table("room_lesson_plans")]
public class RoomLessonPlan
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("connection_room_id")] public Guid ConnectionRoomId { get; set; }
    [Column("name")] public string Name { get; set; } = string.Empty;
    [Column("lessons_count")] public int LessonsCount { get; set; }
    [Column("price")] public decimal Price { get; set; }
    [Column("currency")] public string Currency { get; set; } = "BYN";
    [Column("is_active")] public bool IsActive { get; set; } = true;
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    [ForeignKey(nameof(ConnectionRoomId))] public ConnectionRoom ConnectionRoom { get; set; } = null!;
}

[Table("lesson_top_ups")]
public class LessonTopUp
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("connection_room_id")] public Guid ConnectionRoomId { get; set; }
    [Column("subscription_plan_id")] public Guid? SubscriptionPlanId { get; set; }
    [Column("lessons_count")] public int LessonsCount { get; set; }
    [Column("created_by")] public Guid CreatedBy { get; set; }
    [Column("status")] public LessonTopUpStatus Status { get; set; } = LessonTopUpStatus.active;
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("cancelled_at")] public DateTime? CancelledAt { get; set; }

    [ForeignKey(nameof(ConnectionRoomId))] public ConnectionRoom ConnectionRoom { get; set; } = null!;
    [ForeignKey(nameof(CreatedBy))] public User Creator { get; set; } = null!;
}

[Table("room_lesson_balances")]
public class RoomLessonBalance
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("connection_room_id")] public Guid ConnectionRoomId { get; set; }
    [Column("available_lessons")] public int AvailableLessons { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    [ForeignKey(nameof(ConnectionRoomId))] public ConnectionRoom ConnectionRoom { get; set; } = null!;
}

[Table("chat_conversations")]
public class ChatConversation
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("user1_id")] public Guid User1Id { get; set; }
    [Column("user2_id")] public Guid User2Id { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(User1Id))] public User User1 { get; set; } = null!;
    [ForeignKey(nameof(User2Id))] public User User2 { get; set; } = null!;
    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}

[Table("chat_messages")]
public class ChatMessage
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("conversation_id")] public Guid ConversationId { get; set; }
    [Column("sender_id")] public Guid SenderId { get; set; }
    [Column("text")] public string Text { get; set; } = string.Empty;
    [Column("created_at")] public DateTime CreatedAt { get; set; }
    [Column("updated_at")] public DateTime UpdatedAt { get; set; }

    [ForeignKey(nameof(ConversationId))] public ChatConversation Conversation { get; set; } = null!;
    [ForeignKey(nameof(SenderId))] public User Sender { get; set; } = null!;
}

[Table("notifications")]
public class Notification
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("type")] public NotificationType Type { get; set; }
    [Column("title")] public string Title { get; set; } = string.Empty;
    [Column("text")] public string Text { get; set; } = string.Empty;
    [Column("is_read")] public bool IsRead { get; set; }
    [Column("read_at")] public DateTime? ReadAt { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(UserId))] public User User { get; set; } = null!;
    public ICollection<NotificationDelivery> Deliveries { get; set; } = new List<NotificationDelivery>();
}

[Table("notification_deliveries")]
public class NotificationDelivery
{
    [Key, Column("id")] public Guid Id { get; set; }
    [Column("notification_id")] public Guid NotificationId { get; set; }
    [Column("channel")] public NotificationChannel Channel { get; set; }
    [Column("status")] public NotificationDeliveryStatus Status { get; set; }
    [Column("sent_at")] public DateTime? SentAt { get; set; }
    [Column("error_message")] public string? ErrorMessage { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(NotificationId))] public Notification Notification { get; set; } = null!;
}