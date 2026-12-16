-- Thermodegradation parameters for the single-screw model.
-- Idempotent: safe to run multiple times.
-- Adds parameter definitions (shared with the dual model) and fills
-- default values for polymers that do not have them yet.
-- t_op_eq removed (see Database/Remove_t_op_eq.sql).

BEGIN;

-- 1) Ensure parameter definitions exist (T_ini, T_eqv, t_in_eq).
INSERT INTO public."PolymerParametr" (id_unit, designation, name)
SELECT (SELECT MIN(id) FROM public."Unit"), v.d, 'E'
FROM (VALUES ('T_ini'), ('T_eqv'), ('t_in_eq')) AS v(d)
WHERE NOT EXISTS (
    SELECT 1 FROM public."PolymerParametr" p WHERE p.designation = v.d
);

-- 2) Backfill values for every polymer that has no value for these params.
INSERT INTO public."PolymerParametrValue" (id_polymer, id_parametr, value)
SELECT pol.id, p.id, d.defval
FROM public."Polymer" pol
CROSS JOIN (VALUES
        ('T_ini',   30.0),
        ('T_eqv',  151.0),
        ('t_in_eq', 40.0)
    ) AS d(des, defval)
JOIN public."PolymerParametr" p ON p.designation = d.des
WHERE NOT EXISTS (
    SELECT 1 FROM public."PolymerParametrValue" v
    WHERE v.id_polymer = pol.id AND v.id_parametr = p.id
);

COMMIT;
