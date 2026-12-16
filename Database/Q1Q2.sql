-- Параметр Q1/Q2 для элементов первого шнека двухшнекового экструдера.
-- Идемпотентно: повторный запуск безопасен.

BEGIN;

-- 1) Определение параметра (единица измерения — как у остальных безразмерных
--    параметров элементов шнека, id_unit из существующей "Unit").
INSERT INTO public."ScrewElementParametr" (id_unit, designation, name)
SELECT (SELECT MIN(id) FROM public."Unit"), 'Q1Q2', 'Q1Q2'
WHERE NOT EXISTS (
    SELECT 1 FROM public."ScrewElementParametr" p WHERE p.designation = 'Q1Q2'
);

-- 2) Значение по умолчанию 0.85 для всех существующих элементов шнека.
INSERT INTO public."ScrewElementParametrValue" (id_parametr, id_element, value)
SELECT p.id, e.id, 0.85
FROM public."ScrewElement" e
CROSS JOIN public."ScrewElementParametr" p
WHERE p.designation = 'Q1Q2'
  AND NOT EXISTS (
      SELECT 1 FROM public."ScrewElementParametrValue" v
      WHERE v.id_parametr = p.id AND v.id_element = e.id
  );

COMMIT;
