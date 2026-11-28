DO $$
DECLARE
    -- Пользователи
v_tutor1_id uuid := '11111111-1111-1111-1111-111111111111';
    v_tutor2_id uuid := '22222222-2222-2222-2222-222222222222';
    v_student1_id uuid := '33333333-3333-3333-3333-333333333333';
    v_student2_id uuid := '44444444-4444-4444-4444-444444444444';
    v_parent1_id uuid := '55555555-5555-5555-5555-555555555555';

    -- Профили репетиторов
    v_tp1_id uuid := '11111111-aaaa-aaaa-aaaa-111111111111';
    v_tp2_id uuid := '22222222-aaaa-aaaa-aaaa-222222222222';

    -- Предметы
    v_subj_math uuid := 'aaaa0001-0000-0000-0000-000000000000';
    v_subj_phys uuid := 'aaaa0002-0000-0000-0000-000000000000';
    v_subj_cs   uuid := 'aaaa0003-0000-0000-0000-000000000000';
    v_subj_eng  uuid := 'aaaa0004-0000-0000-0000-000000000000';

    -- Связи репетитор-предмет
    v_ts_math uuid := 'bbbb0001-0000-0000-0000-000000000000';
    v_ts_phys uuid := 'bbbb0002-0000-0000-0000-000000000000';
    v_ts_cs   uuid := 'bbbb0003-0000-0000-0000-000000000000';

    -- Объявления
    v_ad1_id uuid := 'cccc0001-0000-0000-0000-000000000000';
    v_ad2_id uuid := 'cccc0002-0000-0000-0000-000000000000';
    v_ad3_id uuid := 'cccc0003-0000-0000-0000-000000000000';

    -- Комната взаимодействия
    v_room1_id uuid := 'dddd0001-0000-0000-0000-000000000000';
    v_cru_tutor uuid := 'eeee0001-0000-0000-0000-000000000000';
    v_cru_stud  uuid := 'eeee0002-0000-0000-0000-000000000000';
    v_cru_par   uuid := 'eeee0003-0000-0000-0000-000000000000';
    v_card1_id  uuid := 'ffff0001-0000-0000-0000-000000000000';

    -- Занятия и ДЗ
    v_lesson1_id uuid := '10101010-0000-0000-0000-000000000001';
    v_lesson2_id uuid := '10101010-0000-0000-0000-000000000002';
    v_hw1_id     uuid := '20202020-0000-0000-0000-000000000001';
    v_sub1_id    uuid := '30303030-0000-0000-0000-000000000001';

    -- Чат и уведомления
    v_conv1_id  uuid := '40404040-0000-0000-0000-000000000001';
    v_notif1_id uuid := '50505050-0000-0000-0000-000000000001';

    -- Валидный BCrypt-хеш для строки "123456"
    v_pass_hash varchar(255) := '$2a$11$N9qo8uLOickgx2ZMRZoMyeIjZAgcfl7p92ldGxad68LJZdL17lhWy';
BEGIN
    -- 1. Справочник предметов (если еще не добавлены)
INSERT INTO subjects (id, name) VALUES
                                    (v_subj_math, 'Математика'),
                                    (v_subj_phys, 'Физика'),
                                    (v_subj_cs,   'Информатика и программирование'),
                                    (v_subj_eng,  'Английский язык')
    ON CONFLICT (name) DO NOTHING;

-- Забираем реальные ID предметов на случай, если они уже были вставлены ранее
SELECT id INTO v_subj_math FROM subjects WHERE name = 'Математика';
SELECT id INTO v_subj_phys FROM subjects WHERE name = 'Физика';
SELECT id INTO v_subj_cs   FROM subjects WHERE name = 'Информатика и программирование';
SELECT id INTO v_subj_eng  FROM subjects WHERE name = 'Английский язык';

-- 2. Пользователи (2 репетитора, 2 ученика, 1 родитель)
INSERT INTO users (id, email, password_hash, first_name, last_name, middle_name, phone, timezone, is_email_verified) VALUES
                                                                                                                         (v_tutor1_id,   'ivanov@tutor.by',  v_pass_hash, 'Алексей',   'Иванов',   'Сергеевич',   '+375291111111', 'Europe/Minsk', true),
                                                                                                                         (v_tutor2_id,   'smirnova@tutor.by',v_pass_hash, 'Елена',     'Смирнова', 'Викторовна',  '+375292222222', 'Europe/Minsk', true),
                                                                                                                         (v_student1_id, 'kirill@student.by',v_pass_hash, 'Кирилл',    'Хорошко',  'Николаевич',  '+375293333333', 'Europe/Minsk', true),
                                                                                                                         (v_student2_id, 'anna@student.by',  v_pass_hash, 'Анна',      'Ковалёва', 'Андреевна',   '+375294444444', 'Europe/Minsk', true),
                                                                                                                         (v_parent1_id,  'parent@family.by', v_pass_hash, 'Наталья',   'Хорошко',  'Ивановна',    '+375295555555', 'Europe/Minsk', true);

-- 3. Профили репетиторов
INSERT INTO tutor_profiles (id, user_id, bio, experience_years, education, methodology, is_published) VALUES
                                                                                                          (v_tp1_id, v_tutor1_id, 'Подготовка к ЦЭ и ЦТ по математике и физике. Разбор сложных задач олимпиадного уровня.', 7, 'БГУ, физический факультет', 'Индивидуальный план, упор на понимание теории без зубрёжки.', true),
                                                                                                          (v_tp2_id, v_tutor2_id, 'Преподаватель C#, SQL и алгоритмов. Помогаю студентам с курсовыми и подготовкой к собеседованиям.', 5, 'БГУИР, ФКСиС', 'Практико-ориентированный подход с разбором реального кода.', true);

-- 4. Отзывы о репетиторах
INSERT INTO tutor_reviews (tutor_profile_id, author_id, rating, text) VALUES
                                                                          (v_tp1_id, v_parent1_id,  5, 'Отличный преподаватель! Сын подтянул математику с 6 до 9 баллов за два месяца.'),
                                                                          (v_tp2_id, v_student1_id, 5, 'Очень понятно объясняет проектирование баз данных и C#.');

-- 5. Предметы репетиторов
INSERT INTO tutor_subjects (id, tutor_profile_id, subject_id) VALUES
                                                                  (v_ts_math, v_tp1_id, v_subj_math),
                                                                  (v_ts_phys, v_tp1_id, v_subj_phys),
                                                                  (v_ts_cs,   v_tp2_id, v_subj_cs);

-- 6. Объявления репетиторов (сработает триггер trg_validate_tutor_ad_subject)
INSERT INTO tutor_ads (id, tutor_profile_id, tutor_subject_id, title, description, lesson_format, city, status, published_at) VALUES
                                                                                                                                  (v_ad1_id, v_tp1_id, v_ts_math, 'Математика: подготовка к ЦТ/ЦЭ и повышение успеваемости', 'Индивидуальные занятия по алгебре и геометрии для 8-11 классов.', 'online', 'Минск', 'published', now()),
                                                                                                                                  (v_ad2_id, v_tp1_id, v_ts_phys, 'Физика с нуля до 90+ баллов на ЦТ', 'Очные занятия в центре Минска или онлайн на интерактивной доске.', 'offline', 'Минск', 'published', now()),
                                                                                                                                  (v_ad3_id, v_tp2_id, v_ts_cs,   'Программирование на C# и проектирование БД (PostgreSQL)', 'Помощь студентам технических вузов: .NET, EF Core, SQL, триггеры и процедуры.', 'online', 'Минск', 'published', now());

-- 7. Тарифные планы объявлений
INSERT INTO lesson_plans (tutor_ad_id, name, lessons_count, price, currency, is_active) VALUES
                                                                                            (v_ad1_id, 'Разовое занятие (60 мин)', 1, 35.00, 'BYN', true),
                                                                                            (v_ad1_id, 'Абонемент на 8 занятий',  8, 250.00, 'BYN', true),
                                                                                            (v_ad2_id, 'Разовое очное занятие',    1, 40.00, 'BYN', true),
                                                                                            (v_ad3_id, 'Пакет "Курсовой проект" (4 занятия)', 4, 160.00, 'BYN', true);

-- 8. Комната взаимодействия (Репетитор + Ученик + Родитель)
INSERT INTO connection_rooms (id, tutor_subject_id, initiator_id) VALUES
    (v_room1_id, v_ts_math, v_student1_id);

INSERT INTO connection_room_users (id, connection_room_id, user_id, connection_type, status, responded_at) VALUES
                                                                                                               (v_cru_tutor, v_room1_id, v_tutor1_id,   'tutor',   'accepted', now()),
                                                                                                               (v_cru_stud,  v_room1_id, v_student1_id, 'student', 'accepted', now()),
                                                                                                               (v_cru_par,   v_room1_id, v_parent1_id,  'parent',  'accepted', now());

-- 9. Карточка ученика, оценки и заметки (private и shared)
INSERT INTO student_cards (id, student_connection_id, goals, current_level) VALUES
    (v_card1_id, v_cru_stud, 'Сдать ЦЭ по математике на 85+ баллов', 'Уверенная база, нужно подтянуть тригонометрию и стереометрию');

INSERT INTO student_grades (student_card_id, grade, comment) VALUES
                                                                 (v_card1_id, 8, 'Хорошо разобрался с логарифмическими неравенствами'),
                                                                 (v_card1_id, 9, 'Отличное решение задач повышенной сложности');

INSERT INTO student_notes (student_card_id, tutor_id, visibility, text) VALUES
                                                                            (v_card1_id, v_tutor1_id, 'shared',  'Рекомендую уделять 20 минут в день решению тестов из сборника ЦТ.'),
                                                                            (v_card1_id, v_tutor1_id, 'private', 'Личная заметка репетитора: на следующем уроке проверить знание формул приведения.');

-- 10. Баланс и пакеты комнаты
INSERT INTO room_lesson_balances (connection_room_id, available_lessons) VALUES
    (v_room1_id, 7);

INSERT INTO room_lesson_plans (connection_room_id, name, lessons_count, price, currency) VALUES
    (v_room1_id, 'Индивидуальный пакет (8 занятий)', 8, 250.00, 'BYN');

INSERT INTO lesson_top_ups (connection_room_id, lessons_count, created_by, status) VALUES
    (v_room1_id, 8, v_tutor1_id, 'active');

-- 11. Занятия (одно проведённое, одно запланированное)
INSERT INTO lessons (id, connection_room_id, status, starts_at, ends_at, topic, online_url) VALUES
                                                                                                (v_lesson1_id, v_room1_id, 'completed', now() - interval '3 days', now() - interval '3 days' + interval '1 hour', 'Логарифмические уравнения и неравенства', 'https://meet.google.com/abc-defg-hij'),
                                                                                                (v_lesson2_id, v_room1_id, 'scheduled', now() + interval '2 days', now() + interval '2 days' + interval '1 hour', 'Тригонометрические функции и формулы', 'https://meet.google.com/abc-defg-hij');

-- 12. Домашнее задание, решение ученика и проверка
INSERT INTO homeworks (id, lesson_id, title, description, deadline, status, grade, review_comment, reviewed_at, reviewer_id) VALUES
    (v_hw1_id, v_lesson1_id, 'ДЗ №1: Логарифмы', 'Решить задачи №1–15 из прикреплённого методического пособия.', now() - interval '1 day', 'reviewed', 9, 'Всё решено верно, небольшая описка в №12.', now() - interval '12 hours', v_tutor1_id);

INSERT INTO homework_files (homework_id, file_name, file_url, file_size, mime_type) VALUES
    (v_hw1_id, 'logarithms_tasks.pdf', '/uploads/sample_tasks.pdf', 245000, 'application/pdf');

INSERT INTO homework_submissions (id, homework_id, student_id, text) VALUES
    (v_sub1_id, v_hw1_id, v_student1_id, 'Здравствуйте! Выполнил все задания, решение прикрепил.');

INSERT INTO homework_submission_files (submission_id, file_name, file_url, file_size, mime_type) VALUES
    (v_sub1_id, 'solution_khoroshko.pdf', '/uploads/sample_solution.pdf', 512000, 'application/pdf');

-- 13. Диалог в чате и уведомления
INSERT INTO chat_conversations (id, user1_id, user2_id) VALUES
    (v_conv1_id, v_tutor1_id, v_student1_id);

INSERT INTO chat_messages (conversation_id, sender_id, text) VALUES
                                                                 (v_conv1_id, v_tutor1_id,   'Добрый день! Добавил домашнее задание по логарифмам.'),
                                                                 (v_conv1_id, v_student1_id, 'Здравствуйте! Спасибо, уже приступил к решению.');

INSERT INTO notifications (id, user_id, type, title, text, is_read) VALUES
    (v_notif1_id, v_student1_id, 'lesson_reminder', 'Напоминание о занятии', 'Через 2 дня состоится занятие по теме «Тригонометрические функции и формулы».', false);

INSERT INTO notification_deliveries (notification_id, channel, status, sent_at) VALUES
    (v_notif1_id, 'email', 'sent', now());
END $$;