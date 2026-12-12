BEGIN;

-- 1. Id_max (теперь MVUL_max) = 100% для всех плёнок.
UPDATE "ProcessParametrValue"
SET max_value = 100
WHERE id_parametr IN (
    SELECT id FROM "ProcessParametr" WHERE designation = 'Id_max'
);

-- 2. Последний цветовой интервал теперь покрывает MVUL до 10000.
--    Меняем только строки 10..100, чтобы не затронуть пользовательские диапазоны.
UPDATE "ColorInterval"
SET "max_delE" = 10000
WHERE "min_delE" = 10
  AND "max_delE" = 100;

COMMIT;
