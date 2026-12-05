/** Códigos de `UserStatus` (catálogo `userstatus`). */
export const USER_STATUS = {
  active: 'ACT',
  pending: 'PEN',
  rejected: 'REC',
  inactive: 'INA',
  blocked: 'BLO'
} as const;

/** Permisos de la pantalla de usuarios. */
export const USER_PERMISSIONS = {
  view: 'Pages.Security.Users',
  create: 'Pages.Security.Users.Create',
  edit: 'Pages.Security.Users.Edit',
  delete: 'Pages.Security.Users.Delete',
  approve: 'Pages.Security.Users.Approve',
  changeStatus: 'Pages.Security.Users.ChangeStatus',
  import: 'Pages.Security.Users.Import'
} as const;

/** Longitudes del formulario (espejo de `CreateOrEditUserDto` y `RejectUserInput`). */
export const USER_FORM_LIMITS = {
  nameMax: 64,
  emailMax: 256,
  rejectReasonMax: 250
} as const;
