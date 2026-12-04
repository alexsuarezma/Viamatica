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
    item: [req('GetAll', 'GET', svc('Role/GetAll'), 'tokenAdmin'), req('GetAllPermissions', 'GET', svc('Role/GetAllPermissions'), 'tokenAdmin')],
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
      req('Estados GetAll', 'GET', svc('AttentionStatus/GetAll'), 'tokenAdmin'),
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
      req('Beneficios del plan', 'GET', svc('Benefit/GetAll?PlanId={{planId}}'), 'tokenAdmin'),
      req('Planes Lookup', 'GET', svc('Plan/GetLookup'), 'tokenAdvisor'),
      req('Estados de membresía', 'GET', svc('MembershipStatus/GetAll'), 'tokenAdmin'),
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
    ],
  },
  {
    name: '11 dashboard',
    item: [
      req('Usuarios', 'GET', svc('Dashboard/GetUserIndicators'), 'tokenAdmin'),
      req('Puntos', 'GET', svc('Dashboard/GetDeskIndicators'), 'tokenAdmin'),
      req('Personal', 'GET', svc('Dashboard/GetStaffIndicators'), 'tokenAdmin'),
    ],
  },
  {
    name: '12 permisos por rol',
    item: [
      req('Admin sin turnos → 403', 'GET', svc('Ticket/GetTodayBoard'), 'tokenAdmin', { tests: ok(403) }),
      req('Admin sin socios → 403', 'GET', svc('Member/GetAll'), 'tokenAdmin', { tests: ok(403) }),
      req('Asesor sin dashboard → 403', 'GET', svc('Dashboard/GetUserIndicators'), 'tokenAdvisor', { tests: ok(403) }),
      req('Supervisor sin planes → 403', 'GET', svc('Plan/GetAll'), 'tokenSupervisor', { tests: ok(403) }),
      req('Sin token → 401', 'GET', svc('Welcome/GetSummary'), null, { tests: ok(401) }),
    ],
  },
  {
    name: '13 cierre',
    item: [
      req('Cerrar sesión de punto', 'POST', svc('DeskSession/Close'), 'tokenAdvisor'),
      req('Desasignar asesor', 'POST', svc('DeskAssignment/Unassign'), 'tokenSupervisor', { body: { deskId: '{{deskId}}', userId: '{{advisorId}}' } }),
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
    'deskId', 'planId', 'plan2Id', 'memberId', 'ticketId', 'attentionId', 'attention2Id', 'membershipId', 'paymentId'].map((key) => ({ key, value: '' })),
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
