import { ImportDialogConfig } from '@shared/import';

/** Carga masiva de socios (contrato §7.2). */
export const MEMBER_IMPORT: ImportDialogConfig = {
  resource: 'members',
  titleKey: 'Members.Import.Title',
  columns: [
    'Identification',
    'FirstName',
    'LastName',
    'BirthDate',
    'Address',
    'Phone',
    'Email',
    'EmergencyContactName',
    'EmergencyContactPhone'
  ],
  noteKeys: ['Members.Import.TextColumnsHint']
};
