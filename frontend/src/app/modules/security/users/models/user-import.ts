import { ImportDialogConfig } from '@shared/import';

/** Carga masiva de usuarios (contrato §7.2). El aviso de pendientes se agrega si quien importa no puede aprobar. */
export const USER_IMPORT: ImportDialogConfig = {
  resource: 'users',
  titleKey: 'Users.Import.Title',
  columns: ['UserName', 'Name', 'Surname', 'EmailAddress', 'Identification', 'Role', 'Password'],
  optionalColumns: ['Password'],
  noteKeys: ['Import.PasswordHint']
};
