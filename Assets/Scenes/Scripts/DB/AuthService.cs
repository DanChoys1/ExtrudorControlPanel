using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using Database;
using Microsoft.EntityFrameworkCore;
using UnityEngine;

namespace Auth
{
    /// <summary>Данные авторизованного пользователя, которыми пользуется UI.</summary>
    public sealed class AuthUser
    {
        public long Id { get; set; }
        public string Login { get; set; }
        public string Role { get; set; }

        public bool IsAdmin { get { return Role == UserRoles.Admin; } }
    }

    /// <summary>
    /// Авторизация и управление учётными записями.
    /// Все операции синхронные: приложение использует локальную PostgreSQL.
    /// </summary>
    public static class AuthService
    {
        public const string DefaultAdminLogin = "admin";
        public const string DefaultAdminPassword = "admin";

        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int HashIterations = 100000;

        private const string CreateTableSql = @"
CREATE TABLE IF NOT EXISTS public.""Users"" (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    login character varying(64) NOT NULL,
    password_hash text NOT NULL,
    password_salt text NOT NULL,
    is_admin boolean NOT NULL DEFAULT false,
    role character varying(32) NOT NULL DEFAULT 'trainee',
    created_at timestamp with time zone NOT NULL DEFAULT now()
);
CREATE UNIQUE INDEX IF NOT EXISTS ""IX_Users_login"" ON public.""Users"" (login);

ALTER TABLE public.""Users"" ADD COLUMN IF NOT EXISTS role character varying(32);
UPDATE public.""Users"" SET role = 'admin'
    WHERE is_admin = true
      AND (role IS NULL OR role = '' OR role NOT IN ('admin', 'technologist', 'trainee'));
UPDATE public.""Users"" SET role = 'trainee'
    WHERE role IS NULL OR role = '' OR role NOT IN ('admin', 'technologist', 'trainee');
ALTER TABLE public.""Users"" ALTER COLUMN role SET DEFAULT 'trainee';
ALTER TABLE public.""Users"" ALTER COLUMN role SET NOT NULL;
";

        private static bool _databaseReady;

        public static AuthUser CurrentUser { get; private set; }
        public static bool IsAuthenticated { get { return CurrentUser != null; } }
        public static bool IsAdmin { get { return CurrentUser != null && CurrentUser.IsAdmin; } }

        /// <summary>Вызывается после входа/выхода. null — пользователь вышел.</summary>
        public static event Action<AuthUser> CurrentUserChanged;

        public static void EnsureDatabase()
        {
            if (_databaseReady) return;

            using (AuthContext db = new AuthContext())
            {
                db.Database.ExecuteSqlRaw(CreateTableSql);

                if (!db.Users.Any())
                {
                    User admin = new User
                    {
                        Login = DefaultAdminLogin,
                        Role = UserRoles.Admin,
                        CreatedAt = DateTime.UtcNow,
                    };
                    SetPassword(admin, DefaultAdminPassword);
                    db.Users.Add(admin);
                    db.SaveChanges();

                    Debug.Log($"[Auth] Создана учётная запись администратора по умолчанию: {DefaultAdminLogin}/{DefaultAdminPassword}");
                }
            }

            _databaseReady = true;
        }

        public static bool TryLogin(string login, string password, out string error)
        {
            error = null;

            try
            {
                EnsureDatabase();

                string normalizedLogin = NormalizeLogin(login);
                if (string.IsNullOrEmpty(normalizedLogin) || string.IsNullOrEmpty(password))
                {
                    error = "Введите логин и пароль.";
                    return false;
                }

                using (AuthContext db = new AuthContext())
                {
                    User user = db.Users.AsNoTracking().FirstOrDefault(u => u.Login == normalizedLogin);
                    if (user == null || !VerifyPassword(password, user.PasswordHash, user.PasswordSalt))
                    {
                        error = "Неверный логин или пароль.";
                        return false;
                    }

                    CurrentUser = ToAuthUser(user);
                }

                CurrentUserChanged?.Invoke(CurrentUser);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                error = "Не удалось войти: нет связи с базой данных.";
                return false;
            }
        }

        public static void Logout()
        {
            CurrentUser = null;
            CurrentUserChanged?.Invoke(null);
        }

        public static List<AuthUser> GetUsers()
        {
            EnsureDatabase();

            if (!IsAdmin)
            {
                throw new InvalidOperationException("Недостаточно прав для просмотра учётных записей.");
            }

            using (AuthContext db = new AuthContext())
            {
                return db.Users.AsNoTracking()
                    .OrderBy(u => u.Login)
                    .Select(u => new AuthUser
                    {
                        Id = u.Id,
                        Login = u.Login,
                        Role = u.Role,
                    })
                    .ToList();
            }
        }

        public static bool CreateUser(string login, string password, string role, out string error)
        {
            error = null;

            try
            {
                EnsureDatabase();

                if (!IsAdmin)
                {
                    error = "Недостаточно прав.";
                    return false;
                }

                string normalizedLogin = NormalizeLogin(login);
                if (normalizedLogin.Length < 3)
                {
                    error = "Логин должен содержать минимум 3 символа.";
                    return false;
                }

                if (string.IsNullOrEmpty(password) || password.Length < 4)
                {
                    error = "Пароль должен содержать минимум 4 символа.";
                    return false;
                }

                if (!UserRoles.IsValid(role))
                {
                    error = "Выберите роль пользователя.";
                    return false;
                }

                using (AuthContext db = new AuthContext())
                {
                    if (db.Users.Any(u => u.Login == normalizedLogin))
                    {
                        error = "Пользователь с таким логином уже существует.";
                        return false;
                    }

                    User user = new User
                    {
                        Login = normalizedLogin,
                        Role = role,
                        CreatedAt = DateTime.UtcNow,
                    };
                    SetPassword(user, password);

                    db.Users.Add(user);
                    db.SaveChanges();
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                error = "Не удалось создать пользователя: ошибка базы данных.";
                return false;
            }
        }

        /// <summary>
        /// Обновляет логин/роль пользователя. Если newPassword пустой — пароль не меняется.
        /// </summary>
        public static bool UpdateUser(long userId, string login, string role, string newPassword, out string error)
        {
            error = null;

            try
            {
                EnsureDatabase();

                if (!IsAdmin)
                {
                    error = "Недостаточно прав.";
                    return false;
                }

                string normalizedLogin = NormalizeLogin(login);
                if (normalizedLogin.Length < 3)
                {
                    error = "Логин должен содержать минимум 3 символа.";
                    return false;
                }

                if (!string.IsNullOrEmpty(newPassword) && newPassword.Length < 4)
                {
                    error = "Пароль должен содержать минимум 4 символа.";
                    return false;
                }

                if (!UserRoles.IsValid(role))
                {
                    error = "Выберите роль пользователя.";
                    return false;
                }

                using (AuthContext db = new AuthContext())
                {
                    User user = db.Users.FirstOrDefault(u => u.Id == userId);
                    if (user == null)
                    {
                        error = "Пользователь не найден.";
                        return false;
                    }

                    if (db.Users.Any(u => u.Id != userId && u.Login == normalizedLogin))
                    {
                        error = "Пользователь с таким логином уже существует.";
                        return false;
                    }

                    if (CurrentUser != null && CurrentUser.Id == userId && user.Role != role)
                    {
                        error = "Нельзя изменить свою роль.";
                        return false;
                    }

                    if (user.Role == UserRoles.Admin && role != UserRoles.Admin && db.Users.Count(u => u.Role == UserRoles.Admin) <= 1)
                    {
                        error = "Нельзя снять роль администратора с последнего администратора.";
                        return false;
                    }

                    user.Login = normalizedLogin;
                    user.Role = role;

                    if (!string.IsNullOrEmpty(newPassword))
                    {
                        SetPassword(user, newPassword);
                    }

                    db.SaveChanges();

                    if (CurrentUser != null && CurrentUser.Id == userId)
                    {
                        CurrentUser.Login = normalizedLogin;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                error = "Не удалось сохранить пользователя: ошибка базы данных.";
                return false;
            }
        }

        public static bool DeleteUser(long userId, out string error)
        {
            error = null;

            try
            {
                EnsureDatabase();

                if (!IsAdmin)
                {
                    error = "Недостаточно прав.";
                    return false;
                }

                if (CurrentUser != null && CurrentUser.Id == userId)
                {
                    error = "Нельзя удалить текущую учётную запись.";
                    return false;
                }

                using (AuthContext db = new AuthContext())
                {
                    User user = db.Users.FirstOrDefault(u => u.Id == userId);
                    if (user == null)
                    {
                        error = "Пользователь не найден.";
                        return false;
                    }

                    if (user.Role == UserRoles.Admin && db.Users.Count(u => u.Role == UserRoles.Admin) <= 1)
                    {
                        error = "Нельзя удалить последнего администратора.";
                        return false;
                    }

                    db.Users.Remove(user);
                    db.SaveChanges();
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                error = "Не удалось удалить пользователя: ошибка базы данных.";
                return false;
            }
        }

        private static string NormalizeLogin(string login)
        {
            return string.IsNullOrWhiteSpace(login)
                ? string.Empty
                : login.Trim().ToLowerInvariant();
        }

        private static AuthUser ToAuthUser(User user)
        {
            return new AuthUser
            {
                Id = user.Id,
                Login = user.Login,
                Role = user.Role,
            };
        }

        private static void SetPassword(User user, string password)
        {
            byte[] salt = new byte[SaltSize];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            using (Rfc2898DeriveBytes kdf = new Rfc2898DeriveBytes(password, salt, HashIterations, HashAlgorithmName.SHA256))
            {
                user.PasswordSalt = Convert.ToBase64String(salt);
                user.PasswordHash = Convert.ToBase64String(kdf.GetBytes(HashSize));
            }
        }

        private static bool VerifyPassword(string password, string hashBase64, string saltBase64)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(hashBase64) || string.IsNullOrEmpty(saltBase64))
            {
                return false;
            }

            try
            {
                byte[] salt = Convert.FromBase64String(saltBase64);
                byte[] expectedHash = Convert.FromBase64String(hashBase64);

                using (Rfc2898DeriveBytes kdf = new Rfc2898DeriveBytes(password, salt, HashIterations, HashAlgorithmName.SHA256))
                {
                    byte[] actualHash = kdf.GetBytes(expectedHash.Length);
                    return FixedTimeEquals(expectedHash, actualHash);
                }
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
            {
                return false;
            }

            int diff = 0;
            for (int i = 0; i < left.Length; i++)
            {
                diff |= left[i] ^ right[i];
            }

            return diff == 0;
        }
    }
}
