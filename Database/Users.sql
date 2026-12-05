-- Таблица учётных записей приложения.
-- Приложение создаёт её автоматически при первом обращении к авторизации,
-- этот скрипт нужен для ручной подготовки/обновления базы.

CREATE TABLE IF NOT EXISTS public."Users" (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    login character varying(64) NOT NULL,
    password_hash text NOT NULL,
    password_salt text NOT NULL,
    is_admin boolean NOT NULL DEFAULT false,
    role character varying(32) NOT NULL DEFAULT 'trainee',
    created_at timestamp with time zone NOT NULL DEFAULT now()
);

CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_login" ON public."Users" (login);

-- Миграция старых баз: добавляем роль и переносим is_admin.
ALTER TABLE public."Users" ADD COLUMN IF NOT EXISTS role character varying(32);

UPDATE public."Users" SET role = 'admin'
WHERE is_admin = true
  AND (role IS NULL OR role = '' OR role NOT IN ('admin', 'technologist', 'trainee'));

UPDATE public."Users" SET role = 'trainee'
WHERE role IS NULL OR role = '' OR role NOT IN ('admin', 'technologist', 'trainee');

ALTER TABLE public."Users" ALTER COLUMN role SET DEFAULT 'trainee';
ALTER TABLE public."Users" ALTER COLUMN role SET NOT NULL;

-- Роли:
--   admin        — администратор (доступ к управлению учётными записями);
--   technologist — технолог;
--   trainee      — обучаемый.

-- Начальный администратор создаётся приложением автоматически:
--   логин:  admin
--   пароль: admin
-- Пароль хранится в виде PBKDF2-хэша, поэтому вставлять его вручную в SQL не нужно.
