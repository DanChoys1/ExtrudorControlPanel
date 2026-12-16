-- Таблица E/R (интервалы t_eq_int / E_R_int) для полимеров.
-- Идемпотентно: повторный запуск не создаёт дубликаты.
-- Для существующих полимеров без строк заполняются два интервала
-- по умолчанию: (40 / 9000) и (540 / 11000).

BEGIN;

CREATE TABLE IF NOT EXISTS public."ERInterval"
(
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    id_polymer bigint NOT NULL REFERENCES public."Polymer" (id) ON DELETE CASCADE,
    ord integer NOT NULL,
    t_eq_int double precision NOT NULL,
    "E_R_int" double precision NOT NULL,
    CONSTRAINT "UQ_ERInterval_polymer_ord" UNIQUE (id_polymer, ord)
);

CREATE INDEX IF NOT EXISTS "IX_ERInterval_id_polymer"
    ON public."ERInterval" (id_polymer);

INSERT INTO public."ERInterval" (id_polymer, ord, t_eq_int, "E_R_int")
SELECT pol.id, v.ord, v.t_eq_int, v.e_r_int
FROM public."Polymer" pol
CROSS JOIN (VALUES
        (1,  40.0,  9000.0),
        (2, 540.0, 11000.0)
    ) AS v(ord, t_eq_int, e_r_int)
WHERE NOT EXISTS (
    SELECT 1 FROM public."ERInterval" er WHERE er.id_polymer = pol.id
);

COMMIT;
