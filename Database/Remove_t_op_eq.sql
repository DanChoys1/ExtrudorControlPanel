-- Удаление параметра t_op_eq («Оптимальное эквивалентное время…»)
-- из БД. Идемпотентно: повторный запуск безопасен.

BEGIN;

DELETE FROM public."PolymerParametrValue"
WHERE id_parametr IN (
    SELECT id FROM public."PolymerParametr" WHERE designation = 't_op_eq'
);

DELETE FROM public."PolymerParametr"
WHERE designation = 't_op_eq';

COMMIT;
