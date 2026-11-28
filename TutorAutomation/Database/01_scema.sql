-- Включаем расширение для генерации UUID
CREATE EXTENSION IF NOT EXISTS "pgcrypto";

-- ==========================================
-- 1. ПЕРЕЧИСЛИМЫЕ ТИПЫ 
-- ==========================================
CREATE TYPE connection_type AS ENUM ('tutor', 'student', 'parent');
CREATE TYPE connection_status AS ENUM ('pending', 'accepted', 'rejected', 'cancelled', 'blocked');
CREATE TYPE note_visibility AS ENUM ('private', 'shared');
CREATE TYPE lesson_status AS ENUM ('scheduled', 'completed', 'cancelled', 'missed');
CREATE TYPE homework_status AS ENUM ('assigned', 'submitted', 'reviewed');
CREATE TYPE lesson_top_up_status AS ENUM ('active', 'cancelled');
CREATE TYPE tutor_ad_status AS ENUM ('draft', 'published', 'archived');
CREATE TYPE lesson_format AS ENUM ('online', 'offline');
CREATE TYPE notification_type AS ENUM ('lesson_reminder', 'homework_deadline', 'new_message', 'lesson_cancelled', 'lesson_rescheduled', 'other');
CREATE TYPE notification_channel AS ENUM ('email', 'push', 'telegram');
CREATE TYPE notification_delivery_status AS ENUM ('pending', 'sent', 'failed');

-- ==========================================
-- 2. ТАБЛИЦЫ 
-- ==========================================

CREATE TABLE users (
                       id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                       email varchar(255) NOT NULL UNIQUE,
                       password_hash varchar(255) NOT NULL,
                       first_name varchar(100) NOT NULL,
                       last_name varchar(100),
                       middle_name varchar(100),
                       phone varchar(30) UNIQUE,
                       avatar_url text,
                       timezone varchar(50) NOT NULL DEFAULT 'UTC',
                       is_email_verified boolean NOT NULL DEFAULT false,
                       is_active boolean NOT NULL DEFAULT true,
                       created_at timestamptz NOT NULL DEFAULT now(),
                       updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE tutor_profiles (
                                id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                user_id uuid NOT NULL UNIQUE REFERENCES users(id) ON DELETE CASCADE,
                                bio text,
                                experience_years smallint CHECK (experience_years >= 0),
                                education text,
                                methodology text,
                                is_published boolean NOT NULL DEFAULT false,
                                created_at timestamptz NOT NULL DEFAULT now(),
                                updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE tutor_reviews (
                               id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                               tutor_profile_id uuid NOT NULL REFERENCES tutor_profiles(id) ON DELETE CASCADE,
                               author_id uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
                               rating smallint NOT NULL CHECK (rating BETWEEN 1 AND 5),
                               text text,
                               created_at timestamptz NOT NULL DEFAULT now(),
                               updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_tutor_reviews_profile ON tutor_reviews(tutor_profile_id);
CREATE INDEX idx_tutor_reviews_author ON tutor_reviews(author_id);

CREATE TABLE refresh_tokens (
                                id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                                token_hash varchar(255) NOT NULL UNIQUE,
                                expires_at timestamptz NOT NULL,
                                created_at timestamptz NOT NULL DEFAULT now(),
                                revoked_at timestamptz
);
CREATE INDEX idx_refresh_tokens_user ON refresh_tokens(user_id);
CREATE INDEX idx_refresh_tokens_expires ON refresh_tokens(expires_at);

CREATE TABLE subjects (
                          id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                          name varchar(100) NOT NULL UNIQUE,
                          created_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE tutor_subjects (
                                id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                tutor_profile_id uuid NOT NULL REFERENCES tutor_profiles(id) ON DELETE CASCADE,
                                subject_id uuid NOT NULL REFERENCES subjects(id) ON DELETE RESTRICT,
                                created_at timestamptz NOT NULL DEFAULT now(),
                                UNIQUE (tutor_profile_id, subject_id)
);
CREATE INDEX idx_tutor_subjects_subject ON tutor_subjects(subject_id);

CREATE TABLE tutor_ads (
                           id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                           tutor_profile_id uuid NOT NULL REFERENCES tutor_profiles(id) ON DELETE CASCADE,
                           tutor_subject_id uuid NOT NULL REFERENCES tutor_subjects(id) ON DELETE RESTRICT,
                           title varchar(255) NOT NULL,
                           description text NOT NULL,
                           lesson_format lesson_format NOT NULL,
                           city varchar(100),
                           status tutor_ad_status NOT NULL DEFAULT 'draft',
                           created_at timestamptz NOT NULL DEFAULT now(),
                           updated_at timestamptz NOT NULL DEFAULT now(),
                           published_at timestamptz
);
CREATE INDEX idx_tutor_ads_profile ON tutor_ads(tutor_profile_id);
CREATE INDEX idx_tutor_ads_subject ON tutor_ads(tutor_subject_id);
CREATE INDEX idx_tutor_ads_status_city ON tutor_ads(status, city);

CREATE TABLE lesson_plans (
                              id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                              tutor_ad_id uuid NOT NULL REFERENCES tutor_ads(id) ON DELETE CASCADE,
                              name varchar(255) NOT NULL,
                              lessons_count integer NOT NULL CHECK (lessons_count > 0),
                              price decimal(10,2) NOT NULL CHECK (price >= 0),
                              currency varchar(3) NOT NULL DEFAULT 'BYN',
                              is_active boolean NOT NULL DEFAULT true,
                              created_at timestamptz NOT NULL DEFAULT now(),
                              updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_lesson_plans_ad ON lesson_plans(tutor_ad_id);

CREATE TABLE tutor_ad_photos (
                                 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                 tutor_ad_id uuid NOT NULL REFERENCES tutor_ads(id) ON DELETE CASCADE,
                                 file_url text NOT NULL,
                                 sort_order integer NOT NULL DEFAULT 0 CHECK (sort_order >= 0),
                                 created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_tutor_ad_photos_order ON tutor_ad_photos(tutor_ad_id, sort_order);

CREATE TABLE connection_rooms (
                                  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                  tutor_subject_id uuid NOT NULL REFERENCES tutor_subjects(id) ON DELETE RESTRICT,
                                  initiator_id uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
                                  created_at timestamptz NOT NULL DEFAULT now(),
                                  archived_at timestamptz
);
CREATE INDEX idx_connection_rooms_subject ON connection_rooms(tutor_subject_id);
CREATE INDEX idx_connection_rooms_initiator ON connection_rooms(initiator_id);

CREATE TABLE connection_room_users (
                                       id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                       connection_room_id uuid NOT NULL REFERENCES connection_rooms(id) ON DELETE CASCADE,
                                       user_id uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
                                       connection_type connection_type NOT NULL,
                                       status connection_status NOT NULL DEFAULT 'pending',
                                       created_at timestamptz NOT NULL DEFAULT now(),
                                       responded_at timestamptz,
                                       UNIQUE (connection_room_id, user_id)
);
CREATE INDEX idx_cru_room ON connection_room_users(connection_room_id);
CREATE INDEX idx_cru_user ON connection_room_users(user_id);
CREATE INDEX idx_cru_user_status ON connection_room_users(user_id, status);

CREATE TABLE student_cards (
                               id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                               student_connection_id uuid NOT NULL UNIQUE REFERENCES connection_room_users(id) ON DELETE CASCADE,
                               goals text,
                               current_level text,
                               created_at timestamptz NOT NULL DEFAULT now(),
                               updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE student_grades (
                                id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                student_card_id uuid NOT NULL REFERENCES student_cards(id) ON DELETE CASCADE,
                                grade smallint NOT NULL CHECK (grade BETWEEN 1 AND 10),
                                graded_at timestamptz NOT NULL DEFAULT now(),
                                comment text,
                                created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_student_grades_card_date ON student_grades(student_card_id, graded_at);

CREATE TABLE student_notes (
                               id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                               student_card_id uuid NOT NULL REFERENCES student_cards(id) ON DELETE CASCADE,
                               tutor_id uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
                               visibility note_visibility NOT NULL DEFAULT 'private',
                               text text NOT NULL,
                               created_at timestamptz NOT NULL DEFAULT now(),
                               updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_student_notes_card ON student_notes(student_card_id);
CREATE INDEX idx_student_notes_tutor ON student_notes(tutor_id);

CREATE TABLE lessons (
                         id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                         connection_room_id uuid NOT NULL REFERENCES connection_rooms(id) ON DELETE CASCADE,
                         status lesson_status NOT NULL DEFAULT 'scheduled',
                         starts_at timestamptz NOT NULL,
                         ends_at timestamptz NOT NULL,
                         topic text,
                         online_url text,
                         created_at timestamptz NOT NULL DEFAULT now(),
                         updated_at timestamptz NOT NULL DEFAULT now(),
                         CHECK (ends_at > starts_at)
);
CREATE INDEX idx_lessons_room_starts ON lessons(connection_room_id, starts_at);
CREATE INDEX idx_lessons_starts ON lessons(starts_at);
CREATE INDEX idx_lessons_status ON lessons(status);

CREATE TABLE homeworks (
                           id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                           lesson_id uuid NOT NULL REFERENCES lessons(id) ON DELETE CASCADE,
                           title varchar(255) NOT NULL,
                           description text,
                           deadline timestamptz,
                           status homework_status NOT NULL DEFAULT 'assigned',
                           grade smallint CHECK (grade IS NULL OR (grade BETWEEN 1 AND 10)),
                           review_comment text,
                           reviewed_at timestamptz,
                           reviewer_id uuid REFERENCES users(id) ON DELETE SET NULL,
                           created_at timestamptz NOT NULL DEFAULT now(),
                           updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_homeworks_lesson ON homeworks(lesson_id);
CREATE INDEX idx_homeworks_deadline_status ON homeworks(deadline, status);
CREATE INDEX idx_homeworks_reviewer ON homeworks(reviewer_id);

CREATE TABLE homework_files (
                                id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                homework_id uuid NOT NULL REFERENCES homeworks(id) ON DELETE CASCADE,
                                file_name varchar(255) NOT NULL,
                                file_url text NOT NULL,
                                file_size bigint CHECK (file_size >= 0),
                                mime_type varchar(100),
                                created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_homework_files_hw ON homework_files(homework_id);

CREATE TABLE homework_submissions (
                                      id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                      homework_id uuid NOT NULL REFERENCES homeworks(id) ON DELETE CASCADE,
                                      student_id uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
                                      text text,
                                      submitted_at timestamptz NOT NULL DEFAULT now(),
                                      created_at timestamptz NOT NULL DEFAULT now(),
                                      updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_hw_submissions_hw ON homework_submissions(homework_id);
CREATE INDEX idx_hw_submissions_student ON homework_submissions(student_id);

CREATE TABLE homework_submission_files (
                                           id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                           submission_id uuid NOT NULL REFERENCES homework_submissions(id) ON DELETE CASCADE,
                                           file_name varchar(255) NOT NULL,
                                           file_url text NOT NULL,
                                           file_size bigint CHECK (file_size >= 0),
                                           mime_type varchar(100),
                                           created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_hw_sub_files_sub ON homework_submission_files(submission_id);

CREATE TABLE room_lesson_plans (
                                   id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                   connection_room_id uuid NOT NULL REFERENCES connection_rooms(id) ON DELETE CASCADE,
                                   name varchar(255) NOT NULL,
                                   lessons_count integer NOT NULL CHECK (lessons_count > 0),
                                   price decimal(10,2) NOT NULL CHECK (price >= 0),
                                   currency varchar(3) NOT NULL DEFAULT 'BYN',
                                   is_active boolean NOT NULL DEFAULT true,
                                   created_at timestamptz NOT NULL DEFAULT now(),
                                   updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_room_lesson_plans_room ON room_lesson_plans(connection_room_id);

CREATE TABLE lesson_top_ups (
                                id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                connection_room_id uuid NOT NULL REFERENCES connection_rooms(id) ON DELETE CASCADE,
                                subscription_plan_id uuid REFERENCES room_lesson_plans(id) ON DELETE SET NULL,
                                lessons_count integer NOT NULL CHECK (lessons_count > 0),
                                created_by uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
                                status lesson_top_up_status NOT NULL DEFAULT 'active',
                                created_at timestamptz NOT NULL DEFAULT now(),
                                cancelled_at timestamptz
);
CREATE INDEX idx_lesson_top_ups_room ON lesson_top_ups(connection_room_id);
CREATE INDEX idx_lesson_top_ups_room_status ON lesson_top_ups(connection_room_id, status);

CREATE TABLE room_lesson_balances (
                                      id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                      connection_room_id uuid NOT NULL UNIQUE REFERENCES connection_rooms(id) ON DELETE CASCADE,
                                      available_lessons integer NOT NULL DEFAULT 0 CHECK (available_lessons >= 0),
                                      created_at timestamptz NOT NULL DEFAULT now(),
                                      updated_at timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE chat_conversations (
                                    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                    user1_id uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
                                    user2_id uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
                                    created_at timestamptz NOT NULL DEFAULT now(),
                                    UNIQUE (user1_id, user2_id),
                                    CHECK (user1_id <> user2_id)
);
CREATE INDEX idx_chat_conv_user1 ON chat_conversations(user1_id);
CREATE INDEX idx_chat_conv_user2 ON chat_conversations(user2_id);

CREATE TABLE chat_messages (
                               id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                               conversation_id uuid NOT NULL REFERENCES chat_conversations(id) ON DELETE CASCADE,
                               sender_id uuid NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
                               text text NOT NULL,
                               created_at timestamptz NOT NULL DEFAULT now(),
                               updated_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_chat_messages_conv_created ON chat_messages(conversation_id, created_at);
CREATE INDEX idx_chat_messages_sender ON chat_messages(sender_id);

CREATE TABLE notifications (
                               id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                               user_id uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
                               type notification_type NOT NULL,
                               title varchar(255) NOT NULL,
                               text text NOT NULL,
                               is_read boolean NOT NULL DEFAULT false,
                               read_at timestamptz,
                               created_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_notifications_user_created ON notifications(user_id, created_at);
CREATE INDEX idx_notifications_user_read_created ON notifications(user_id, is_read, created_at);

CREATE TABLE notification_deliveries (
                                         id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                                         notification_id uuid NOT NULL REFERENCES notifications(id) ON DELETE CASCADE,
                                         channel notification_channel NOT NULL,
                                         status notification_delivery_status NOT NULL DEFAULT 'pending',
                                         sent_at timestamptz,
                                         error_message text,
                                         created_at timestamptz NOT NULL DEFAULT now(),
                                         UNIQUE (notification_id, channel)
);
CREATE INDEX idx_notif_deliveries_status_channel ON notification_deliveries(status, channel);