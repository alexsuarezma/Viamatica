/** Permisos de la pantalla de puntos de atención. */
export const FRONT_DESK_PERMISSIONS = {
  view: 'Pages.Attention.FrontDesks',
  create: 'Pages.Attention.FrontDesks.Create',
  edit: 'Pages.Attention.FrontDesks.Edit',
  delete: 'Pages.Attention.FrontDesks.Delete',
  changeStatus: 'Pages.Attention.FrontDesks.ChangeStatus'
} as const;

/** Máximo de asesores activos por punto (REQ-R04). */
export const MAX_ADVISORS_PER_DESK = 2;

/** Longitud máxima del nombre (`CreateOrEditFrontDeskDto.name`). */
export const FRONT_DESK_NAME_MAX = 50;
