namespace Database
{
    /// <summary>
    /// Роли учётных записей. Значения хранятся в БД в нижнем регистре.
    /// </summary>
    public static class UserRoles
    {
        public const string Admin = "admin";
        public const string Technologist = "technologist";
        public const string Trainee = "trainee";

        public static readonly string[] All = { Admin, Technologist, Trainee };

        public static bool IsValid(string role)
        {
            return role == Admin || role == Technologist || role == Trainee;
        }

        public static string GetDisplayName(string role)
        {
            switch (role)
            {
                case Admin:
                    return "Администратор";
                case Technologist:
                    return "Технолог";
                case Trainee:
                    return "Обучаемый";
                default:
                    return role;
            }
        }
    }
}
