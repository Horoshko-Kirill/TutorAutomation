namespace TutorAutomation.Models;

public enum ConnectionType
{
    tutor,
    student,
    parent
}

public enum ConnectionStatus
{
    pending,
    accepted,
    rejected,
    cancelled,
    blocked
}

public enum NoteVisibility
{
    @private,
    shared
}

public enum LessonStatus
{
    scheduled,
    completed,
    cancelled,
    missed
}

public enum HomeworkStatus
{
    assigned,
    submitted,
    reviewed
}

public enum LessonTopUpStatus
{
    active,
    cancelled
}

public enum TutorAdStatus
{
    draft,
    published,
    archived
}

public enum LessonFormat
{
    online,
    offline
}

public enum NotificationType
{
    lesson_reminder,
    homework_deadline,
    new_message,
    lesson_cancelled,
    lesson_rescheduled,
    other
}

public enum NotificationChannel
{
    email,
    push,
    telegram
}

public enum NotificationDeliveryStatus
{
    pending,
    sent,
    failed
}