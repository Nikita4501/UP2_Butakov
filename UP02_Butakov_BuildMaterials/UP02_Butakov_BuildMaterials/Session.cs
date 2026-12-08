namespace UP02_Butakov_BuildMaterials
{
    public static class Session
    {
        public static Users CurrentUser { get; set; }

        public static bool IsGuest
        {
            get { return CurrentUser == null; }
        }

        public static bool IsAdmin
        {
            get { return CurrentUser != null && CurrentUser.Roles.Name == "Администратор"; }
        }

        public static bool IsManager
        {
            get { return CurrentUser != null && CurrentUser.Roles.Name == "Менеджер"; }
        }

        public static string FIO
        {
            get
            {
                if (CurrentUser == null)
                {
                    return "Гость";
                }
                return CurrentUser.Surname + " " + CurrentUser.Name + " " + CurrentUser.Patronymic;
            }
        }
    }
}
