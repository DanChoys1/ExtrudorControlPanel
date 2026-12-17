-- Эталонная шкала цветов термодеструкции 0-100% (индекс Id, %).
-- Применять к базе Extrusion (PostgreSQL), из которой работает Unity-проект.
--
-- Поля "min_delE"/"max_delE" в "ColorInterval" исторически хранят границы
-- индекса Id (%), а не отклонение dE. "Film"."max_delE" остаётся допустимым
-- цветовым отклонением (10) и границами Id не является.
--
-- Скрипт идемпотентен: повторный запуск не создаёт дубликаты строк.
-- Актуальная шкала для всех плёнок:
--   0-0 (эталон), 0-2, 2-5, 5-8, 8-10, 10-20, 20-40, 40-60, 60-80, 80-100.

BEGIN;

-- 1. Резервная копия исходных интервалов. При повторном запуске не перезаписывается.
CREATE TABLE IF NOT EXISTS "ColorInterval_backup_thermodegradation" AS
SELECT * FROM "ColorInterval";

-- Гарантируем наличие колонки Max dE у плёнки.
ALTER TABLE "Film"
    ADD COLUMN IF NOT EXISTS "max_delE" double precision NOT NULL DEFAULT 0;

-- 2. Гарантируем базовую строку у каждой плёнки.
INSERT INTO "ColorInterval"
    (film_id, "min_delE", "max_delE", is_base_color, l, a, b)
SELECT f.id, 0, 0, true, 94.677734, -0.01642108, -0.079500675
FROM "Film" f
WHERE NOT EXISTS (
    SELECT 1 FROM "ColorInterval" ci
    WHERE ci.film_id = f.id AND ci.is_base_color = true
);

-- Удаляем возможные дубли базовой строки (оставляем одну с минимальным id).
WITH ranked AS (
    SELECT id,
           row_number() OVER (PARTITION BY film_id ORDER BY id) AS rn
    FROM "ColorInterval"
    WHERE is_base_color = true
)
DELETE FROM "ColorInterval" ci
USING ranked r
WHERE ci.id = r.id AND r.rn > 1;

-- Приводим эталонную строку к единым значениям для всех плёнок.
UPDATE "ColorInterval"
SET "min_delE" = 0,
    "max_delE" = 0,
    is_base_color = true,
    l = 94.677734,
    a = -0.01642108,
    b = -0.079500675
WHERE is_base_color = true;

-- 3. Удаляем старые небазовые интервалы у всех плёнок.
DELETE FROM "ColorInterval"
WHERE is_base_color = false;

-- 4. Вставляем 9 небазовых интервалов 0-100% для каждой плёнки.
INSERT INTO "ColorInterval"
    (film_id, "min_delE", "max_delE", is_base_color, l, a, b)
SELECT f.id, v.min_id, v.max_id, false, v.l, v.a, v.b
FROM "Film" f
CROSS JOIN (VALUES
    (0,   2,   91.00, -0.50,  4.00),  -- лёгкое пожелтение
    (2,   5,   88.00,  0.00,  8.00),  -- светлый кремово-жёлтый
    (5,   8,   84.00,  1.50, 14.00),  -- жёлтый
    (8,   10,  80.00,  3.00, 20.00),  -- золотисто-жёлтый
    (10,  20,  74.00,  5.00, 27.00),  -- светло-коричневый
    (20,  40,  65.00,  8.00, 32.00),  -- бежево-коричневый
    (40,  60,  55.00, 10.00, 30.00),  -- коричневый
    (60,  80,  42.00,  9.00, 23.00),  -- тёмно-коричневый
    (80,  100, 28.00,  6.00, 14.00)   -- сильно деструктированный
) AS v(min_id, max_id, l, a, b);

-- 5. Допустимое отклонение dE по умолчанию.
UPDATE "Film" SET "max_delE" = 10 WHERE "max_delE" = 0;

COMMIT;
