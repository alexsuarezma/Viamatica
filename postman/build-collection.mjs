// Genera postman/GimnasioAtencion.postman_collection.json (contrato API v1).
// Uso: node postman/build-collection.mjs
// La colección es autocontenida: el Admin crea un supervisor y un asesor con nombres únicos por corrida.
import { writeFileSync } from 'node:fs';

const ok = (code = 200) => [
  `pm.test('HTTP ${code}', () => pm.response.to.have.status(${code}));`,
];
const save = (variable, expr) => [`if (pm.response.code === 200) { pm.collectionVariables.set('${variable}', pm.response.json().result${expr}); }`];

function req(name, method, path, token, { body, tests = ok(), pre } = {}) {
  const request = {
    method,
    header: [
      ...(token ? [{ key: 'Authorization', value: `Bearer {{${token}}}` }] : []),
      { key: 'Content-Type', value: 'application/json' },
    ],
    url: { raw: `{{baseUrl}}${path}`, host: ['{{baseUrl}}'], path: path.split('?')[0].split('/').filter(Boolean) },
  };
  const query = path.split('?')[1];
  if (query) {
    request.url.query = query.split('&').map((p) => ({ key: p.split('=')[0], value: p.split('=')[1] }));
  }
  if (body) {
    request.body = { mode: 'raw', raw: JSON.stringify(body, null, 2) };
  }
  const event = [{ listen: 'test', script: { type: 'text/javascript', exec: tests } }];
  if (pre) {
    event.unshift({ listen: 'prerequest', script: { type: 'text/javascript', exec: pre } });
  }
  return { name, request, event };
}

const svc = (s) => `/api/services/app/${s}`;
// Código de 3 letras al azar ('Z' + 2) para catálogos con PK de texto, distinto en cada corrida.
const randomCode = (variable) => [`const a = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ'; pm.collectionVariables.set('${variable}', 'Z' + a[Math.floor(Math.random()*26)] + a[Math.floor(Math.random()*26)]);`];
const login = (name, user, password, variable) =>
  req(name, 'POST', '/api/TokenAuth/Authenticate', null, {
    body: { userNameOrEmailAddress: user, password, rememberClient: false },
    tests: [
      ...ok(),
      "pm.test('JWE de 5 partes', () => pm.expect(pm.response.json().result.accessToken.split('.').length).to.eql(5));",
      `pm.collectionVariables.set('${variable}', pm.response.json().result.accessToken);`,
    ],
  });
const newUser = (role, prefix) => ({
  userName: `${prefix}{{run}}`,
  name: role,
  surname: 'Postman',
  emailAddress: `${prefix}{{run}}@correo.com`,
  identification: `${prefix === 'sup' ? '17' : '18'}{{runShort}}`,
  roleName: role,
  password: '{{demoPassword}}',
});

// Subida multipart; la ruta del archivo es relativa a la carpeta postman/ (newman --working-dir postman).
const upload = (name, path, token, file) => {
  const item = req(name, 'POST', path, token, {
    tests: [...ok(), "pm.test('reporta filas con error', () => pm.expect(pm.response.json().result.failed).to.be.above(0));"],
  });
  item.request.header = item.request.header.filter((h) => h.key !== 'Content-Type');
  item.request.body = { mode: 'formdata', formdata: [{ key: 'file', type: 'file', src: file }] };
  return item;
};

const folders = [
  {
    name: '00 Auth y preparación',
    item: [
      req('Health', 'GET', '/health', null),
      login('Login Admin', 'administrador01', '{{adminPassword}}', 'tokenAdmin'),
      req('Crear supervisor (Admin → ACT)', 'POST', svc('UserAdministration/CreateOrEdit'), 'tokenAdmin', {
        body: newUser('Supervisor', 'sup'),
        pre: [
          "const t = Date.now().toString();",
          "pm.collectionVariables.set('run', t.slice(-10));",
          "pm.collectionVariables.set('runShort', t.slice(-8));",
        ],
        tests: [...ok(), "pm.test('ACT', () => pm.expect(pm.response.json().result.statusId).to.eql('ACT'));", ...save('supervisorId', '.id')],
      }),
      req('Crear asesor (Admin → ACT)', 'POST', svc('UserAdministration/CreateOrEdit'), 'tokenAdmin', {
        body: newUser('Asesor', 'ase'),
        tests: [...ok(), ...save('advisorId', '.id')],
      }),
      login('Login Supervisor', 'sup{{run}}', '{{demoPassword}}', 'tokenSupervisor'),
      login('Login Asesor', 'ase{{run}}', '{{demoPassword}}', 'tokenAdvisor'),
      req('Menú del asesor (BD por rol)', 'GET', svc('Menu/GetMyMenu'), 'tokenAdvisor', {
        tests: [...ok(), "pm.test('sin Dashboard', () => pm.expect(JSON.stringify(pm.response.json().result)).to.not.include('Menu.Dashboard'));"],
      }),
      req('Bienvenida', 'GET', svc('Welcome/GetSummary'), 'tokenSupervisor'),
    ],
  },
  {
    name: '01 rol',
    item: [
      req('GetAll', 'GET', svc('Role/GetAll'), 'tokenAdmin'),
      req('GetAllPermissions', 'GET', svc('Role/GetAllPermissions'), 'tokenAdmin'),
      req('Crear', 'POST', svc('Role/Create'), 'tokenAdmin', {
        body: { name: 'RolPostman{{run}}', displayName: 'Rol Postman', description: 'Prueba', grantedPermissions: ['Pages.Dashboard'] },
        tests: [...ok(), ...save('roleId', '.id')],
      }),
      req('Get', 'GET', svc('Role/Get?Id={{roleId}}'), 'tokenAdmin'),
      req('Editar', 'PUT', svc('Role/Update'), 'tokenAdmin', {
        body: { id: '{{roleId}}', name: 'RolPostman{{run}}', displayName: 'Rol Postman editado', description: 'Prueba', grantedPermissions: [] },
      }),
      req('Renombrar rol estático → 400', 'PUT', svc('Role/Update'), 'tokenAdmin', {
        pre: [`pm.sendRequest({ url: pm.variables.replaceIn('{{baseUrl}}/api/services/app/Role/GetAll?MaxResultCount=100'), header: { Authorization: 'Bearer ' + pm.collectionVariables.get('tokenAdmin') } }, (e, r) => { const s = r.json().result.items.find(x => x.name === 'Supervisor'); pm.collectionVariables.set('supervisorRoleId', s.id); });`],
        body: { id: '{{supervisorRoleId}}', name: 'Supervisor2', displayName: 'Supervisor', grantedPermissions: [] },
        tests: ok(400),
      }),
      req('Eliminar', 'DELETE', svc('Role/Delete?Id={{roleId}}'), 'tokenAdmin'),
    ],
  },
  {
    name: '02 userstatus',
    item: [
      req('GetAll', 'GET', svc('UserStatus/GetAll'), 'tokenAdmin'),
      req('Crear', 'POST', svc('UserStatus/CreateOrEdit'), 'tokenAdmin', {
        pre: ["const a = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ'; pm.collectionVariables.set('statusCode', 'Z' + a[Math.floor(Math.random()*26)] + a[Math.floor(Math.random()*26)]);"],
        body: { id: '{{statusCode}}', isNew: true, description: 'Estado Postman', isActive: true },
      }),
      req('Editar', 'POST', svc('UserStatus/CreateOrEdit'), 'tokenAdmin', { body: { id: '{{statusCode}}', isNew: false, description: 'Estado Postman editado' } }),
      req('Eliminar', 'DELETE', svc('UserStatus/Delete?Id={{statusCode}}'), 'tokenAdmin'),
      req('Eliminar de sistema → 400', 'DELETE', svc('UserStatus/Delete?Id=ACT'), 'tokenAdmin', { tests: ok(400) }),
    ],
  },
  {
    name: '03 user',
    item: [
      req('GetAll (Admin)', 'GET', svc('UserAdministration/GetAll'), 'tokenAdmin'),
      req('Supervisor crea asesor → PEN', 'POST', svc('UserAdministration/CreateOrEdit'), 'tokenSupervisor', {
        body: { ...newUser('Asesor', 'pen'), identification: '19{{runShort}}' },
        tests: [...ok(), "pm.test('PEN', () => pm.expect(pm.response.json().result.statusId).to.eql('PEN'));", ...save('pendingId', '.id')],
      }),
      req('Supervisor no edita → 403', 'POST', svc('UserAdministration/CreateOrEdit'), 'tokenSupervisor', {
        body: { id: '{{pendingId}}', ...newUser('Asesor', 'pen'), identification: '19{{runShort}}' },
        tests: ok(403),
      }),
      req('Pendientes', 'GET', svc('UserAdministration/GetPendingApprovals'), 'tokenAdmin'),
      req('Rechazar', 'POST', svc('UserAdministration/Reject'), 'tokenAdmin', { body: { id: '{{pendingId}}', reason: 'Prueba Postman' } }),
      req('GetForEdit', 'GET', svc('UserAdministration/GetForEdit?Id={{supervisorId}}'), 'tokenAdmin'),
      req('Roles asignables', 'GET', svc('UserAdministration/GetAssignableRoles'), 'tokenAdmin'),
      req('Sesiones de usuario', 'GET', svc('UserSession/GetAll'), 'tokenAdmin'),
      req('Editar supervisor (Admin)', 'POST', svc('UserAdministration/CreateOrEdit'), 'tokenAdmin', {
        body: { id: '{{supervisorId}}', ...newUser('Supervisor', 'sup'), name: 'Supervisor editado', password: null },
      }),
      req('Inactivar supervisor', 'POST', svc('UserAdministration/ChangeStatus'), 'tokenAdmin', { body: { id: '{{supervisorId}}', statusId: 'INA' } }),
      req('Reactivar supervisor', 'POST', svc('UserAdministration/ChangeStatus'), 'tokenAdmin', { body: { id: '{{supervisorId}}', statusId: 'ACT' } }),
      req('Desbloquear', 'POST', svc('UserAdministration/Unlock'), 'tokenAdmin', { body: { id: '{{supervisorId}}' } }),
      req('Eliminar rechazado', 'DELETE', svc('UserAdministration/Delete?Id={{pendingId}}'), 'tokenAdmin'),
      login('Login Supervisor otra vez (la inactivación revocó su token)', 'sup{{run}}', '{{demoPassword}}', 'tokenSupervisor'),
      req('Recuperar contraseña (anónimo, siempre OK)', 'POST', svc('Account/SendPasswordResetCode'), null, { body: { emailAddress: 'no.existe@correo.com' } }),
    ],
  },
  {
    name: '04 frontdesk',
    item: [
      req('Crear', 'POST', svc('FrontDesk/CreateOrEdit'), 'tokenAdmin', { body: { name: 'Punto Postman {{run}}', isActive: true }, tests: [...ok(), ...save('deskId', '.id')] }),
      req('GetAll', 'GET', svc('FrontDesk/GetAll'), 'tokenAdmin'),
      req('Editar', 'POST', svc('FrontDesk/CreateOrEdit'), 'tokenAdmin', { body: { id: '{{deskId}}', name: 'Punto Postman {{run}} B', isActive: true } }),
      req('Lookup', 'GET', svc('FrontDesk/GetLookup'), 'tokenSupervisor'),
    ],
  },
  {
    name: '05 attentiontype y attentionstatus',
    item: [
      req('Tipos GetAll', 'GET', svc('AttentionType/GetAll'), 'tokenAdmin'),
      req('Tipos Lookup', 'GET', svc('AttentionType/GetLookup'), 'tokenSupervisor'),
      req('Tipo: crear', 'POST', svc('AttentionType/CreateOrEdit'), 'tokenAdmin', { pre: randomCode('typeCode'), body: { id: '{{typeCode}}', isNew: true, description: 'Tipo Postman' } }),
      req('Tipo: editar', 'POST', svc('AttentionType/CreateOrEdit'), 'tokenAdmin', { body: { id: '{{typeCode}}', isNew: false, description: 'Tipo Postman editado' } }),
      req('Tipo: eliminar', 'DELETE', svc('AttentionType/Delete?Id={{typeCode}}'), 'tokenAdmin'),
      req('Estados GetAll', 'GET', svc('AttentionStatus/GetAll'), 'tokenAdmin'),
      req('Estado: crear', 'POST', svc('AttentionStatus/CreateOrEdit'), 'tokenAdmin', {
        pre: randomCode('attentionStatusCode'),
        body: { isNew: true, code: '{{attentionStatusCode}}', description: 'Estado Postman' },
        tests: [...ok(), ...save('attentionStatusId', '.id')],
      }),
      req('Estado: editar', 'POST', svc('AttentionStatus/CreateOrEdit'), 'tokenAdmin', { body: { id: '{{attentionStatusId}}', isNew: false, description: 'Estado Postman editado' } }),
      req('Estado: eliminar', 'DELETE', svc('AttentionStatus/Delete?Id={{attentionStatusId}}'), 'tokenAdmin'),
      req('Estado de sistema → 400', 'DELETE', svc('AttentionStatus/Delete?Id=1'), 'tokenAdmin', { tests: ok(400) }),
    ],
  },
  {
    name: '06 userdesk',
    item: [
      req('Asesores asignables', 'GET', svc('DeskAssignment/GetAssignableAdvisors'), 'tokenSupervisor'),
      req('Asignar', 'POST', svc('DeskAssignment/Assign'), 'tokenSupervisor', { body: { deskId: '{{deskId}}', userId: '{{advisorId}}' } }),
      req('Tablero', 'GET', svc('DeskAssignment/GetDeskBoard'), 'tokenSupervisor'),
      req('Asesor abre sesión de punto', 'POST', svc('DeskSession/Open'), 'tokenAdvisor'),
      req('Heartbeat', 'POST', svc('DeskSession/Heartbeat'), 'tokenAdvisor'),
    ],
  },
  {
    name: '07 plan, benefit y catálogos de membresía',
    item: [
      req('Crear plan', 'POST', svc('Plan/CreateOrEdit'), 'tokenAdmin', {
        body: { name: 'Plan Postman {{run}}', description: 'Prueba', durationMonths: 3, price: 75.5, isActive: true, benefits: [{ name: 'Duchas' }, { name: 'Lockers' }] },
        tests: [...ok(), ...save('planId', '.id')],
      }),
      req('Crear segundo plan', 'POST', svc('Plan/CreateOrEdit'), 'tokenAdmin', {
        body: { name: 'Plan Postman {{run}} B', durationMonths: 1, price: 30, isActive: true, benefits: [] },
        tests: [...ok(), ...save('plan2Id', '.id')],
      }),
      req('Plan: GetAll', 'GET', svc('Plan/GetAll'), 'tokenAdmin'),
      req('Plan: GetForEdit', 'GET', svc('Plan/GetForEdit?Id={{planId}}'), 'tokenAdmin'),
      req('Plan: editar', 'POST', svc('Plan/CreateOrEdit'), 'tokenAdmin', {
        body: { id: '{{planId}}', name: 'Plan Postman {{run}}', description: 'Prueba editada', durationMonths: 3, price: 80, isActive: true, benefits: [{ name: 'Duchas' }] },
      }),
      req('Plan con precio 0 → 400', 'POST', svc('Plan/CreateOrEdit'), 'tokenAdmin', { body: { name: 'Plan inválido {{run}}', durationMonths: 1, price: 0, isActive: true, benefits: [] }, tests: ok(400) }),
      req('Beneficio: crear', 'POST', svc('Benefit/CreateOrEdit'), 'tokenAdmin', { body: { planId: '{{planId}}', name: 'Toalla' }, tests: [...ok(), ...save('benefitId', '.id')] }),
      req('Beneficio: editar', 'POST', svc('Benefit/CreateOrEdit'), 'tokenAdmin', { body: { id: '{{benefitId}}', planId: '{{planId}}', name: 'Toalla y casillero' } }),
      req('Beneficios del plan', 'GET', svc('Benefit/GetAll?PlanId={{planId}}'), 'tokenAdmin'),
      req('Beneficio: eliminar', 'DELETE', svc('Benefit/Delete?Id={{benefitId}}'), 'tokenAdmin'),
      req('Planes Lookup', 'GET', svc('Plan/GetLookup'), 'tokenAdvisor'),
      req('Estados de membresía', 'GET', svc('MembershipStatus/GetAll'), 'tokenAdmin'),
      req('Estado de membresía: crear', 'POST', svc('MembershipStatus/CreateOrEdit'), 'tokenAdmin', { pre: randomCode('membershipStatusCode'), body: { id: '{{membershipStatusCode}}', isNew: true, description: 'Estado Postman' } }),
      req('Estado de membresía: editar', 'POST', svc('MembershipStatus/CreateOrEdit'), 'tokenAdmin', { body: { id: '{{membershipStatusCode}}', isNew: false, description: 'Estado Postman editado' } }),
      req('Estado de membresía: eliminar', 'DELETE', svc('MembershipStatus/Delete?Id={{membershipStatusCode}}'), 'tokenAdmin'),
      req('Formas de pago GetAll', 'GET', svc('PaymentMethod/GetAll'), 'tokenAdmin'),
      req('Forma de pago: crear', 'POST', svc('PaymentMethod/CreateOrEdit'), 'tokenAdmin', { body: { isNew: true, description: 'Pago Postman {{run}}', isActive: true }, tests: [...ok(), ...save('paymentMethodId', '.id')] }),
      req('Forma de pago: editar (inactivar)', 'POST', svc('PaymentMethod/CreateOrEdit'), 'tokenAdmin', { body: { id: '{{paymentMethodId}}', isNew: false, description: 'Pago Postman {{run}}', isActive: false } }),
      req('Forma de pago: eliminar', 'DELETE', svc('PaymentMethod/Delete?Id={{paymentMethodId}}'), 'tokenAdmin'),
      req('Formas de pago Lookup', 'GET', svc('PaymentMethod/GetLookup'), 'tokenAdvisor'),
    ],
  },
  {
    name: '08 member',
    item: [
      req('Registrar socio', 'POST', svc('Member/CreateOrEdit'), 'tokenAdvisor', {
        body: {
          firstName: 'Socio', lastName: 'Postman', identification: '13{{runShort}}', birthDate: '1995-05-05',
          email: 'socio{{run}}@correo.com', phone: '0991234567', address: 'Av. 9 de Octubre 123 y Malecón',
          emergencyContactName: 'Contacto', emergencyContactPhone: '0987654321',
        },
        tests: [...ok(), ...save('memberId', '.id')],
      }),
      req('Menor de 16 → 400', 'POST', svc('Member/CreateOrEdit'), 'tokenAdvisor', {
        body: {
          firstName: 'Joven', lastName: 'Postman', identification: '14{{runShort}}', birthDate: '2020-01-01',
          email: 'joven@correo.com', phone: '0991234567', address: 'Av. 9 de Octubre 123 y Malecón',
          emergencyContactName: 'Contacto', emergencyContactPhone: '0987654321',
        },
        tests: ok(400),
      }),
      req('Buscar por identificación', 'GET', svc('Member/GetByIdentification?Identification=13{{runShort}}'), 'tokenAdvisor'),
      req('GetAll', 'GET', svc('Member/GetAll'), 'tokenAdvisor'),
      req('GetForEdit', 'GET', svc('Member/GetForEdit?Id={{memberId}}'), 'tokenAdvisor'),
      req('Editar', 'POST', svc('Member/CreateOrEdit'), 'tokenAdvisor', {
        body: {
          id: '{{memberId}}', firstName: 'Socio', lastName: 'Postman Editado', birthDate: '1995-05-05',
          email: 'socio{{run}}@correo.com', phone: '0991234567', address: 'Av. 9 de Octubre 456 y Malecón',
          emergencyContactName: 'Contacto', emergencyContactPhone: '0987654321',
        },
      }),
      req('Registrar socio duplicado → 400', 'POST', svc('Member/CreateOrEdit'), 'tokenAdvisor', {
        body: {
          firstName: 'Otro', lastName: 'Socio', identification: '13{{runShort}}', birthDate: '1990-01-01',
          email: 'otro@correo.com', phone: '0991234567', address: 'Av. 9 de Octubre 123 y Malecón',
          emergencyContactName: 'Contacto', emergencyContactPhone: '0987654321',
        },
        tests: ok(400),
      }),
    ],
  },
  {
    name: '09 ticket y attention',
    item: [
      req('Emitir turno', 'POST', svc('Ticket/Issue'), 'tokenSupervisor', {
        body: { attentionTypeId: 'INS', deskId: '{{deskId}}' },
        tests: [...ok(), "pm.test('código AAA9999', () => pm.expect(pm.response.json().result.code).to.match(/^INS\\d{4}$/));", ...save('ticketId', '.id')],
      }),
      req('Tablero del día', 'GET', svc('Ticket/GetTodayBoard'), 'tokenSupervisor'),
      req('Cola del asesor', 'GET', svc('Attention/GetMyQueue'), 'tokenAdvisor'),
      req('Tomar turno', 'POST', svc('Attention/Start'), 'tokenAdvisor', { body: { ticketId: '{{ticketId}}' }, tests: [...ok(), ...save('attentionId', '.id')] }),
      req('Finalizar sin socio → 400', 'POST', svc('Attention/Complete'), 'tokenAdvisor', { body: { id: '{{attentionId}}' }, tests: ok(400) }),
      req('Identificar socio', 'POST', svc('Attention/IdentifyMember'), 'tokenAdvisor', { body: { attentionId: '{{attentionId}}', memberId: '{{memberId}}' } }),
      req('Finalizar', 'POST', svc('Attention/Complete'), 'tokenAdvisor', { body: { id: '{{attentionId}}' } }),
      req('Agregar proceso PAG', 'POST', svc('Attention/AddProcess'), 'tokenAdvisor', {
        body: { ticketId: '{{ticketId}}', attentionTypeId: 'PAG' },
        tests: [...ok(), ...save('attention2Id', '.id')],
      }),
      req('Finalizar proceso', 'POST', svc('Attention/Complete'), 'tokenAdvisor', { body: { id: '{{attention2Id}}' } }),
      req('Turno anulable sólo pendiente', 'POST', svc('Ticket/Annul'), 'tokenSupervisor', { body: { ticketId: '{{ticketId}}', reason: 'Prueba' }, tests: ok(400) }),
      req('Detalle del turno', 'GET', svc('Ticket/Get?Id={{ticketId}}'), 'tokenSupervisor'),
      req('Emitir otro turno', 'POST', svc('Ticket/Issue'), 'tokenSupervisor', { body: { attentionTypeId: 'PAG', deskId: '{{deskId}}' }, tests: [...ok(), ...save('ticket2Id', '.id')] }),
      req('Reasignar turno pendiente', 'POST', svc('Ticket/Reassign'), 'tokenSupervisor', { body: { ticketId: '{{ticket2Id}}', deskId: '{{deskId}}' } }),
      req('Anular turno pendiente', 'POST', svc('Ticket/Annul'), 'tokenSupervisor', { body: { ticketId: '{{ticket2Id}}', reason: 'Prueba Postman' } }),
      req('Atenciones del asesor', 'GET', svc('Attention/GetAll'), 'tokenAdvisor'),
      req('Turnos por rango', 'GET', svc('Ticket/GetAll'), 'tokenSupervisor'),
    ],
  },
  {
    name: '10 membership y payment',
    item: [
      req('Inscribir', 'POST', svc('Membership/Enroll'), 'tokenAdvisor', {
        body: { memberId: '{{memberId}}', planId: '{{planId}}', paymentMethodId: 1 },
        tests: [...ok(), ...save('membershipId', '.membership.id')],
      }),
      req('Segunda vigente → 400', 'POST', svc('Membership/Enroll'), 'tokenAdvisor', { body: { memberId: '{{memberId}}', planId: '{{planId}}', paymentMethodId: 1 }, tests: ok(400) }),
      req('Cambiar forma de pago', 'POST', svc('Membership/ChangePaymentMethod'), 'tokenAdvisor', { body: { membershipId: '{{membershipId}}', paymentMethodId: 4 } }),
      req('Historial de formas de pago', 'GET', svc('Membership/GetPaymentMethodChanges?Id={{membershipId}}'), 'tokenAdvisor'),
      req('Registrar pago', 'POST', svc('Payment/Create'), 'tokenAdvisor', { body: { memberId: '{{memberId}}', amount: 25.5 }, tests: [...ok(), ...save('paymentId', '.id')] }),
      req('Anular pago', 'DELETE', svc('Payment/Delete?Id={{paymentId}}'), 'tokenAdvisor'),
      req('Cambiar de plan', 'POST', svc('Membership/ChangePlan'), 'tokenAdvisor', {
        body: { membershipId: '{{membershipId}}', newPlanId: '{{plan2Id}}' },
        tests: [...ok(), "pm.test('CPL', () => pm.expect(pm.response.json().result.statusId).to.eql('CPL'));", ...save('membershipId', '.id')],
      }),
      req('Cancelar', 'POST', svc('Membership/Cancel'), 'tokenAdvisor', { body: { membershipId: '{{membershipId}}', reason: 'Prueba Postman' } }),
      req('Historial del socio', 'GET', svc('Member/GetHistory?Id={{memberId}}'), 'tokenAdvisor'),
      req('Membresías', 'GET', svc('Membership/GetAll?MemberId={{memberId}}'), 'tokenAdvisor'),
      req('Pagos', 'GET', svc('Payment/GetAll?MemberId={{memberId}}'), 'tokenAdvisor'),
      req('Inactivar socio', 'POST', svc('Member/ChangeStatus'), 'tokenAdvisor', { body: { id: '{{memberId}}', isActive: false } }),
      req('Eliminar socio', 'DELETE', svc('Member/Delete?Id={{memberId}}'), 'tokenAdvisor'),
    ],
  },
  {
    name: '11 importación (carga masiva)',
    item: [
      req('Plantilla de usuarios (csv)', 'GET', '/api/import/users/template?format=csv', 'tokenAdmin'),
      req('Plantilla de socios (xlsx)', 'GET', '/api/import/members/template?format=xlsx', 'tokenAdvisor'),
      upload('Importar usuarios con errores', '/api/import/users', 'tokenAdmin', 'samples/usuarios-errores.csv'),
      upload('Importar socios con errores', '/api/import/members', 'tokenAdvisor', 'samples/socios-errores.csv'),
      req('Asesor no importa usuarios → 403', 'GET', '/api/import/users/template?format=csv', 'tokenAdvisor', { tests: ok(403) }),
    ],
  },
  {
    name: '12 dashboard',
    item: [
      req('Usuarios', 'GET', svc('Dashboard/GetUserIndicators'), 'tokenAdmin'),
      req('Puntos', 'GET', svc('Dashboard/GetDeskIndicators'), 'tokenAdmin'),
      req('Personal', 'GET', svc('Dashboard/GetStaffIndicators'), 'tokenAdmin'),
    ],
  },
  {
    name: '13 permisos por rol',
    item: [
      req('Admin sin turnos → 403', 'GET', svc('Ticket/GetTodayBoard'), 'tokenAdmin', { tests: ok(403) }),
      req('Admin sin socios → 403', 'GET', svc('Member/GetAll'), 'tokenAdmin', { tests: ok(403) }),
      req('Asesor sin dashboard → 403', 'GET', svc('Dashboard/GetUserIndicators'), 'tokenAdvisor', { tests: ok(403) }),
      req('Supervisor sin planes → 403', 'GET', svc('Plan/GetAll'), 'tokenSupervisor', { tests: ok(403) }),
      req('Sin token → 401', 'GET', svc('Welcome/GetSummary'), null, { tests: ok(401) }),
    ],
  },
  {
    name: '14 cierre',
    item: [
      req('Cerrar sesión de punto', 'POST', svc('DeskSession/Close'), 'tokenAdvisor'),
      req('Desasignar asesor', 'POST', svc('DeskAssignment/Unassign'), 'tokenSupervisor', { body: { deskId: '{{deskId}}', userId: '{{advisorId}}' } }),
      req('Inactivar punto', 'POST', svc('FrontDesk/ChangeStatus'), 'tokenAdmin', { body: { id: '{{deskId}}', isActive: false } }),
      req('Eliminar punto', 'DELETE', svc('FrontDesk/Delete?Id={{deskId}}'), 'tokenAdmin'),
      req('Eliminar segundo plan', 'DELETE', svc('Plan/Delete?Id={{plan2Id}}'), 'tokenAdmin'),
      req('Logout asesor', 'POST', '/api/TokenAuth/Logout', 'tokenAdvisor'),
      req('Token revocado → 401', 'GET', svc('Welcome/GetSummary'), 'tokenAdvisor', { tests: ok(401) }),
    ],
  },
];

const collection = {
  info: {
    name: 'Gimnasio Atención — API v1',
    description: 'Contrato docs/api/contrato-api.md v1. Definir adminPassword y demoPassword en el entorno (no se versionan).',
    schema: 'https://schema.getpostman.com/json/collection/v2.1.0/collection.json',
  },
  item: folders,
  variable: ['run', 'runShort', 'tokenAdmin', 'tokenSupervisor', 'tokenAdvisor', 'supervisorId', 'advisorId', 'pendingId', 'statusCode',
    'deskId', 'planId', 'plan2Id', 'memberId', 'ticketId', 'ticket2Id', 'attentionId', 'attention2Id', 'membershipId', 'paymentId',
    'roleId', 'supervisorRoleId', 'typeCode', 'attentionStatusCode', 'attentionStatusId', 'benefitId', 'membershipStatusCode', 'paymentMethodId'].map((key) => ({ key, value: '' })),
};

const env = (name, baseUrl) => ({
  name,
  values: [
    { key: 'baseUrl', value: baseUrl, enabled: true },
    { key: 'adminPassword', value: '', type: 'secret', enabled: true },
    { key: 'demoPassword', value: '', type: 'secret', enabled: true },
  ],
});

writeFileSync(new URL('./GimnasioAtencion.postman_collection.json', import.meta.url), JSON.stringify(collection, null, 2));
writeFileSync(new URL('./local.postman_environment.json', import.meta.url), JSON.stringify(env('local', 'https://localhost:44311'), null, 2));
writeFileSync(new URL('./docker.postman_environment.json', import.meta.url), JSON.stringify(env('docker', 'http://localhost:4200'), null, 2));
console.log(`Colección: ${folders.reduce((n, f) => n + f.item.length, 0)} requests en ${folders.length} carpetas`);
