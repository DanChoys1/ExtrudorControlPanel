-- УСТАРЕЛО: историческая перекалибровка цветовых интервалов под Id
-- (шкала до 10000%). НЕ ЗАПУСКАТЬ после Database/ColorInterval_Thermodegradation.sql:
-- этот скрипт откатит палитру к старым границам 0-10000%.
-- Актуальная эталонная шкала 0-100% задаётся ColorInterval_Thermodegradation.sql.
--
-- Перекалибровка цветовых интервалов под Id (индекс термодеструкции термопласта).
--
-- Причина: после перехода на Id в ColorInterval остались пороги старого
-- индекса Id (0-1, 1-5, 5-10, 10-10000). Все реальные Id > 10 %, поэтому
-- выбирался последний интервал с чёрным цветом и dE = 94.68 не менялся.
--
-- Новая шкала задана в единицах Id, % (поля min_delE/max_delE сохранены
-- ради совместимости схемы и кода). Базовый интервал (IsBaseColor = true)
-- остаётся 0-0 и используется только как эталон для расчёта dE.
--
-- Сценарии и плёнки:
--   Scen1      -> Film1
--   Scena2     -> Film2
--   ScenDual1  -> Film1
--   ScenDual2  -> FilmDual1
--   ScenDual3  -> FilmDual1
--   TOPP       -> TOPP
--   JAN        -> JAN
--
-- Скрипт идемпотентен: повторный запуск заменяет небазовые интервалы
-- всех текущих плёнок на тот же набор. Для новой БД выполнять после
-- Database/ColorInterval.sql (старый файл создаёт базовую таблицу).

BEGIN;

-- 1. Резервная копия. При повторном запуске не перезаписывается,
--    поэтому в ней остаются интервалы до первой миграции.
CREATE TABLE IF NOT EXISTS "ColorInterval_backup_mvul" AS
SELECT * FROM "ColorInterval";

-- 2. Гарантируем наличие базового цвета у каждой плёнки.
INSERT INTO "ColorInterval"
    (film_id, "min_delE", "max_delE", is_base_color, l, a, b)
SELECT f.id, 0, 0, true, 94.677734, -0.01642108, -0.079500675
FROM "Film" f
WHERE NOT EXISTS (
    SELECT 1 FROM "ColorInterval" ci
    WHERE ci.film_id = f.id AND ci.is_base_color = true
);

-- 3. Удаляем старые небазовые интервалы (пороги старого Id).
DELETE FROM "ColorInterval"
WHERE is_base_color = false;

-- 4. Новая шкала Id для всех плёнок.
--    Границы 75-100 и 100-150 привязаны к пределу Id_max = 100 %.
--    Lab-палитра — стартовая; при наличии измеренных цветов заменить
--    L/a/b на эталонные значения, границы Id оставить.
INSERT INTO "ColorInterval"
    (film_id, "min_delE", "max_delE", is_base_color, l, a, b)
SELECT f.id, v.min_mvul, v.max_mvul, false, v.l, v.a, v.b
FROM "Film" f
CROSS JOIN (VALUES
    (0,    10,   88.0, 0.0,  5.0),  -- dE ~ 8.39, в допуске 10
    (10,   20,   82.0, 1.0, 10.0),  -- dE ~ 16.23
    (20,   30,   75.0, 2.0, 15.0),  -- dE ~ 24.87
    (30,   50,   65.0, 4.0, 22.0),  -- dE ~ 37.21
    (50,   75,   55.0, 6.0, 28.0),  -- dE ~ 48.98
    (75,   100,  45.0, 8.0, 24.0),  -- dE ~ 55.78
    (100,  150,  32.0, 7.0, 17.0),  -- dE ~ 65.34
    (150,  300,  18.0, 4.0,  9.0),  -- dE ~ 77.32
    (300, 10000,  5.0, 1.0,  3.0)   -- dE ~ 89.74
) AS v(min_mvul, max_mvul, l, a, b);

COMMIT;
