using System;

#nullable disable

namespace Database
{
    /// <summary>
    /// Учётная запись приложения. Пароль хранится только в виде PBKDF2-хэша и соли.
    /// </summary>
    public partial class User
    {
        public long Id { get; set; }
        public string Login { get; set; }
        public string PasswordHash { get; set; }
        public string PasswordSalt { get; set; }
        public string Role { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
