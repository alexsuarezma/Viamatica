namespace StarterKit.Project.Authorization
{
    /// <summary>
    /// Árbol de permisos <c>Pages.{Modulo}.{Recurso}[.Accion]</c> (contrato de API §8). Reemplaza a los permisos de la plantilla
    /// (<c>Pages.Users</c>, <c>Pages.Users.Activation</c>, <c>Pages.Roles</c>, S-20). La asignación por rol está en <see cref="RolePermissionMatrix"/>.
    /// </summary>
    public static class PermissionNames
    {
        // Dashboard
        public const string Pages_Dashboard = "Pages.Dashboard";

        // Security
        public const string Pages_Security = "Pages.Security";

        public const string Pages_Security_Users = "Pages.Security.Users";
        public const string Pages_Security_Users_Create = "Pages.Security.Users.Create";
        public const string Pages_Security_Users_Edit = "Pages.Security.Users.Edit";
        public const string Pages_Security_Users_Delete = "Pages.Security.Users.Delete";
        public const string Pages_Security_Users_Approve = "Pages.Security.Users.Approve";
        public const string Pages_Security_Users_ChangeStatus = "Pages.Security.Users.ChangeStatus";
        public const string Pages_Security_Users_Import = "Pages.Security.Users.Import";

        public const string Pages_Security_Roles = "Pages.Security.Roles";

        public const string Pages_Security_UserStatuses = "Pages.Security.UserStatuses";
        public const string Pages_Security_UserStatuses_Create = "Pages.Security.UserStatuses.Create";
        public const string Pages_Security_UserStatuses_Edit = "Pages.Security.UserStatuses.Edit";
        public const string Pages_Security_UserStatuses_Delete = "Pages.Security.UserStatuses.Delete";

        public const string Pages_Security_Menus = "Pages.Security.Menus";
        public const string Pages_Security_Menus_Create = "Pages.Security.Menus.Create";
        public const string Pages_Security_Menus_Edit = "Pages.Security.Menus.Edit";
        public const string Pages_Security_Menus_Delete = "Pages.Security.Menus.Delete";

        public const string Pages_Security_UserSessions = "Pages.Security.UserSessions";
        public const string Pages_Security_UserSessions_ChangeStatus = "Pages.Security.UserSessions.ChangeStatus";

        // Attention
        public const string Pages_Attention = "Pages.Attention";

        public const string Pages_Attention_FrontDesks = "Pages.Attention.FrontDesks";
        public const string Pages_Attention_FrontDesks_Create = "Pages.Attention.FrontDesks.Create";
        public const string Pages_Attention_FrontDesks_Edit = "Pages.Attention.FrontDesks.Edit";
        public const string Pages_Attention_FrontDesks_Delete = "Pages.Attention.FrontDesks.Delete";
        public const string Pages_Attention_FrontDesks_ChangeStatus = "Pages.Attention.FrontDesks.ChangeStatus";

        public const string Pages_Attention_AttentionTypes = "Pages.Attention.AttentionTypes";
        public const string Pages_Attention_AttentionTypes_Create = "Pages.Attention.AttentionTypes.Create";
        public const string Pages_Attention_AttentionTypes_Edit = "Pages.Attention.AttentionTypes.Edit";
        public const string Pages_Attention_AttentionTypes_Delete = "Pages.Attention.AttentionTypes.Delete";

        public const string Pages_Attention_AttentionStatuses = "Pages.Attention.AttentionStatuses";
        public const string Pages_Attention_AttentionStatuses_Create = "Pages.Attention.AttentionStatuses.Create";
        public const string Pages_Attention_AttentionStatuses_Edit = "Pages.Attention.AttentionStatuses.Edit";
        public const string Pages_Attention_AttentionStatuses_Delete = "Pages.Attention.AttentionStatuses.Delete";

        public const string Pages_Attention_DeskAssignments = "Pages.Attention.DeskAssignments";
        public const string Pages_Attention_DeskAssignments_Create = "Pages.Attention.DeskAssignments.Create";
        public const string Pages_Attention_DeskAssignments_Delete = "Pages.Attention.DeskAssignments.Delete";

        public const string Pages_Attention_DeskSessions = "Pages.Attention.DeskSessions";
        public const string Pages_Attention_DeskSessions_ChangeStatus = "Pages.Attention.DeskSessions.ChangeStatus";

        public const string Pages_Attention_Tickets = "Pages.Attention.Tickets";
        public const string Pages_Attention_Tickets_Create = "Pages.Attention.Tickets.Create";
        public const string Pages_Attention_Tickets_Edit = "Pages.Attention.Tickets.Edit";
        public const string Pages_Attention_Tickets_Delete = "Pages.Attention.Tickets.Delete";

        public const string Pages_Attention_Attentions = "Pages.Attention.Attentions";
        public const string Pages_Attention_Attentions_Create = "Pages.Attention.Attentions.Create";
        public const string Pages_Attention_Attentions_Edit = "Pages.Attention.Attentions.Edit";

        // Members
        public const string Pages_Members = "Pages.Members";

        public const string Pages_Members_Members = "Pages.Members.Members";
        public const string Pages_Members_Members_Create = "Pages.Members.Members.Create";
        public const string Pages_Members_Members_Edit = "Pages.Members.Members.Edit";
        public const string Pages_Members_Members_Delete = "Pages.Members.Members.Delete";
        public const string Pages_Members_Members_ChangeStatus = "Pages.Members.Members.ChangeStatus";
        public const string Pages_Members_Members_Import = "Pages.Members.Members.Import";

        // Memberships
        public const string Pages_Memberships = "Pages.Memberships";

        public const string Pages_Memberships_Plans = "Pages.Memberships.Plans";
        public const string Pages_Memberships_Plans_Create = "Pages.Memberships.Plans.Create";
        public const string Pages_Memberships_Plans_Edit = "Pages.Memberships.Plans.Edit";
        public const string Pages_Memberships_Plans_Delete = "Pages.Memberships.Plans.Delete";

        public const string Pages_Memberships_Benefits = "Pages.Memberships.Benefits";
        public const string Pages_Memberships_Benefits_Create = "Pages.Memberships.Benefits.Create";
        public const string Pages_Memberships_Benefits_Edit = "Pages.Memberships.Benefits.Edit";
        public const string Pages_Memberships_Benefits_Delete = "Pages.Memberships.Benefits.Delete";

        public const string Pages_Memberships_MembershipStatuses = "Pages.Memberships.MembershipStatuses";
        public const string Pages_Memberships_MembershipStatuses_Create = "Pages.Memberships.MembershipStatuses.Create";
        public const string Pages_Memberships_MembershipStatuses_Edit = "Pages.Memberships.MembershipStatuses.Edit";
        public const string Pages_Memberships_MembershipStatuses_Delete = "Pages.Memberships.MembershipStatuses.Delete";

        public const string Pages_Memberships_PaymentMethods = "Pages.Memberships.PaymentMethods";
        public const string Pages_Memberships_PaymentMethods_Create = "Pages.Memberships.PaymentMethods.Create";
        public const string Pages_Memberships_PaymentMethods_Edit = "Pages.Memberships.PaymentMethods.Edit";
        public const string Pages_Memberships_PaymentMethods_Delete = "Pages.Memberships.PaymentMethods.Delete";

        public const string Pages_Memberships_Memberships = "Pages.Memberships.Memberships";
        public const string Pages_Memberships_Memberships_Create = "Pages.Memberships.Memberships.Create";
        public const string Pages_Memberships_Memberships_Edit = "Pages.Memberships.Memberships.Edit";
        public const string Pages_Memberships_Memberships_ChangeStatus = "Pages.Memberships.Memberships.ChangeStatus";

        public const string Pages_Memberships_Payments = "Pages.Memberships.Payments";
        public const string Pages_Memberships_Payments_Create = "Pages.Memberships.Payments.Create";
        public const string Pages_Memberships_Payments_Delete = "Pages.Memberships.Payments.Delete";
    }
}
