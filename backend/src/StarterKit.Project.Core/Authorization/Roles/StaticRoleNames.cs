namespace StarterKit.Project.Authorization.Roles
{
    public static class StaticRoleNames
    {
        public static class Host
        {
            public const string Admin = "Admin";
        }

        /// <summary>Roles del tenant Default (único). Un rol por usuario (S-07); los asignables son Supervisor y Asesor.</summary>
        public static class Tenants
        {
            public const string Admin = "Admin";
            public const string Supervisor = "Supervisor";
            public const string Advisor = "Asesor";

            public const string AdminDisplayName = "Administrador";
            public const string SupervisorDisplayName = "Supervisor";
            public const string AdvisorDisplayName = "Asesor";

            /// <summary>Roles que se pueden asignar al crear o editar un usuario.</summary>
            public static readonly string[] Assignable = { Supervisor, Advisor };

            public static readonly string[] All = { Admin, Supervisor, Advisor };
        }
    }
}
