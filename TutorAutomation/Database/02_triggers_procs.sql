-- ==========================================
-- 1. ТРИГГЕРЫ
-- ==========================================

-- Триггер 1: Автообновление updated_at
CREATE OR REPLACE FUNCTION fn_set_updated_at()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = now();
RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_users_updated_at BEFORE UPDATE ON users FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();
CREATE TRIGGER trg_tutor_profiles_updated_at BEFORE UPDATE ON tutor_profiles FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();
CREATE TRIGGER trg_tutor_ads_updated_at BEFORE UPDATE ON tutor_ads FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();
CREATE TRIGGER trg_lessons_updated_at BEFORE UPDATE ON lessons FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();
CREATE TRIGGER trg_homeworks_updated_at BEFORE UPDATE ON homeworks FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();
CREATE TRIGGER trg_student_cards_updated_at BEFORE UPDATE ON student_cards FOR EACH ROW EXECUTE FUNCTION fn_set_updated_at();

-- Триггер 2: Согласованность профиля репетитора и предмета в объявлении
CREATE OR REPLACE FUNCTION fn_validate_tutor_ad_subject()
RETURNS TRIGGER AS $$
DECLARE
v_profile_id uuid;
BEGIN
SELECT tutor_profile_id INTO v_profile_id
FROM tutor_subjects WHERE id = NEW.tutor_subject_id;

IF v_profile_id IS NULL OR v_profile_id <> NEW.tutor_profile_id THEN
        RAISE EXCEPTION 'Объявление должно ссылаться на предмет, принадлежащий данному репетитору';
END IF;
RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_validate_tutor_ad_subject
    BEFORE INSERT OR UPDATE ON tutor_ads
                         FOR EACH ROW EXECUTE FUNCTION fn_validate_tutor_ad_subject();

-- Триггер 3: Проверка интервала и пересечения расписания в комнате
CREATE OR REPLACE FUNCTION fn_validate_lesson_interval()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.ends_at <= NEW.starts_at THEN
        RAISE EXCEPTION 'Время окончания занятия должно быть позже времени начала';
END IF;

    IF EXISTS (
        SELECT 1 FROM lessons
        WHERE connection_room_id = NEW.connection_room_id
          AND id <> COALESCE(NEW.id, '00000000-0000-0000-0000-000000000000'::uuid)
          AND status = 'scheduled'
          AND (NEW.starts_at, NEW.ends_at) OVERLAPS (starts_at, ends_at)
    ) THEN
        RAISE EXCEPTION 'Конфликт расписания: в этой комнате уже запланировано занятие на это время';
END IF;
RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_validate_lesson_interval
    BEFORE INSERT OR UPDATE ON lessons
                         FOR EACH ROW EXECUTE FUNCTION fn_validate_lesson_interval();

-- Триггер 4: Проверка заполнения оценки и проверяющего при переводе ДЗ в reviewed
CREATE OR REPLACE FUNCTION fn_validate_homework_review()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.status = 'reviewed' THEN
        IF NEW.grade IS NULL OR NEW.reviewer_id IS NULL THEN
            RAISE EXCEPTION 'Для проверенного задания необходимо указать оценку и проверяющего';
END IF;
        IF NEW.reviewed_at IS NULL THEN
            NEW.reviewed_at = now();
END IF;
END IF;
RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_validate_homework_review
    BEFORE INSERT OR UPDATE ON homeworks
                         FOR EACH ROW EXECUTE FUNCTION fn_validate_homework_review();

-- ==========================================
-- 2. ХРАНИМЫЕ ПРОЦЕДУРЫ
-- ==========================================

-- Процедура 1: Создание комнаты, добавление участников, карточки ученика и баланса
CREATE OR REPLACE PROCEDURE sp_create_connection_room(
    p_tutor_subject_id uuid,
    p_tutor_user_id uuid,
    p_student_user_id uuid
)
LANGUAGE plpgsql AS $$
DECLARE
v_room_id uuid := gen_random_uuid();
    v_student_conn_id uuid := gen_random_uuid();
BEGIN
INSERT INTO connection_rooms (id, tutor_subject_id, initiator_id)
VALUES (v_room_id, p_tutor_subject_id, p_student_user_id);

INSERT INTO connection_room_users (id, connection_room_id, user_id, connection_type, status, responded_at)
VALUES (gen_random_uuid(), v_room_id, p_tutor_user_id, 'tutor', 'accepted', now());

INSERT INTO connection_room_users (id, connection_room_id, user_id, connection_type, status, responded_at)
VALUES (v_student_conn_id, v_room_id, p_student_user_id, 'student', 'accepted', now());

INSERT INTO student_cards (id, student_connection_id, goals, current_level)
VALUES (gen_random_uuid(), v_student_conn_id, 'Повышение успеваемости', 'Базовый');

INSERT INTO room_lesson_balances (id, connection_room_id, available_lessons)
VALUES (gen_random_uuid(), v_room_id, 0);
END;
$$;

-- Процедура 2: Пополнение баланса занятий
CREATE OR REPLACE PROCEDURE sp_create_lesson_top_up(
    p_room_id uuid,
    p_lessons_count integer,
    p_created_by uuid
)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_lessons_count <= 0 THEN
        RAISE EXCEPTION 'Количество занятий для пополнения должно быть больше 0';
END IF;

INSERT INTO lesson_top_ups (id, connection_room_id, lessons_count, created_by, status)
VALUES (gen_random_uuid(), p_room_id, p_lessons_count, p_created_by, 'active');

UPDATE room_lesson_balances
SET available_lessons = available_lessons + p_lessons_count,
    updated_at = now()
WHERE connection_room_id = p_room_id;
END;
$$;

-- Процедура 3: Изменение статуса занятия со списанием баланса
CREATE OR REPLACE PROCEDURE sp_change_lesson_status(
    p_lesson_id uuid,
    p_new_status lesson_status
)
LANGUAGE plpgsql AS $$
DECLARE
v_old_status lesson_status;
    v_room_id uuid;
    v_balance integer;
BEGIN
SELECT status, connection_room_id INTO v_old_status, v_room_id
FROM lessons WHERE id = p_lesson_id FOR UPDATE;

IF v_old_status = p_new_status THEN
        RETURN;
END IF;

    IF v_old_status = 'scheduled' AND p_new_status IN ('completed', 'missed') THEN
SELECT available_lessons INTO v_balance
FROM room_lesson_balances WHERE connection_room_id = v_room_id FOR UPDATE;

IF v_balance < 1 THEN
            RAISE EXCEPTION 'Недостаточно оплаченных занятий на балансе комнаты';
END IF;

UPDATE room_lesson_balances
SET available_lessons = available_lessons - 1, updated_at = now()
WHERE connection_room_id = v_room_id;
END IF;

UPDATE lessons SET status = p_new_status WHERE id = p_lesson_id;
END;
$$;

-- Процедура 4: Проверка домашнего задания
CREATE OR REPLACE PROCEDURE sp_review_homework(
    p_homework_id uuid,
    p_grade smallint,
    p_comment text,
    p_reviewer_id uuid
)
LANGUAGE plpgsql AS $$
BEGIN
UPDATE homeworks
SET status = 'reviewed',
    grade = p_grade,
    review_comment = p_comment,
    reviewer_id = p_reviewer_id,
    reviewed_at = now()
WHERE id = p_homework_id;
END;
$$;

-- ==========================================
-- 3. ПОЛЬЗОВАТЕЛЬСКИЕ ФУНКЦИИ
-- ==========================================

CREATE OR REPLACE FUNCTION fn_get_tutor_avg_rating(p_tutor_profile_id uuid)
RETURNS numeric(3,2) AS $$
BEGIN
RETURN COALESCE(
        (SELECT ROUND(AVG(rating)::numeric, 2) FROM tutor_reviews WHERE tutor_profile_id = p_tutor_profile_id),
        0.00
       );
END;
$$ LANGUAGE plpgsql;

CREATE OR REPLACE FUNCTION fn_get_student_avg_grade(p_student_card_id uuid)
RETURNS numeric(4,2) AS $$
BEGIN
RETURN COALESCE(
        (SELECT ROUND(AVG(grade)::numeric, 2) FROM student_grades WHERE student_card_id = p_student_card_id),
        0.00
       );
END;
$$ LANGUAGE plpgsql;

CREATE OR REPLACE FUNCTION fn_count_upcoming_lessons(p_user_id uuid)
RETURNS integer AS $$
BEGIN
RETURN (
    SELECT COUNT(*)::integer
    FROM lessons l
             JOIN connection_room_users cru ON cru.connection_room_id = l.connection_room_id
    WHERE cru.user_id = p_user_id
      AND cru.status = 'accepted'
      AND l.status = 'scheduled'
      AND l.starts_at > now()
);
END;
$$ LANGUAGE plpgsql;