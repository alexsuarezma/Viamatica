# Prueba .NET Core – Angular

## Formato de entrega

- **Formato de entrega:** Inicia con un primer commit y se envía el link del repositorio respondiendo a este correo. Finalizado el tiempo deberá subir un último commit y se deberá notificar al correo. En caso de requerir más tiempo por favor comunicarlo a el correo, pero debe realizar un commit para registrar avances.
- **Recordatorio:** el postulante debe utilizar la opción "Responder a todos" en el hilo del correo de la evaluación.

---

## Esquema de base de datos

Se tiene el siguiente esquema de base de datos para la gestión de atención en los puntos de servicio de una cadena de gimnasios (**ESQUEMA DE EJEMPLO, SE PUEDE MODIFICAR DE SER NECESARIO**).

> **Leyenda:** `PK` = clave primaria · `FK` = clave foránea · `PF` = clave primaria y foránea

### rol
| Campo | Tipo | Clave |
|---|---|---|
| rolid | INTEGER | PK |
| rolname | VARCHAR(50) | |

### userstatus
| Campo | Tipo | Clave |
|---|---|---|
| statusid | VARCHAR(3) | PK |
| description | VARCHAR(50) | |

### user
| Campo | Tipo | Clave |
|---|---|---|
| userid | INTEGER | PK |
| username | VARCHAR(50) | |
| email | VARCHAR(200) | |
| password | VARCHAR(200) | |
| identification | VARCHAR(200) | |
| rolid | INTEGER | FK → rol |
| creationdate | DATETIME | |
| usercreate | INTEGER | |
| userapproval | INTEGER | |
| dateapproval | DATETIME | |
| statusid | VARCHAR(3) | FK → userstatus |

### userdesk
| Campo | Tipo | Clave |
|---|---|---|
| userid | INTEGER | PF → user |
| deskid | INTEGER | PF → frontdesk |

### frontdesk
| Campo | Tipo | Clave |
|---|---|---|
| deskid | INTEGER | PK |
| description | VARCHAR(50) | |
| active | CHAR(1) | |

### ticket
| Campo | Tipo | Clave |
|---|---|---|
| ticketid | INTEGER | PK |
| code | VARCHAR(7) | |
| date | DATETIME | |
| deskid | INTEGER | FK → frontdesk |
| usersupervisorid | INTEGER | |

### attentiontype
| Campo | Tipo | Clave |
|---|---|---|
| typeid | VARCHAR(3) | PK |
| description | VARCHAR(100) | |

### attentionstatus
| Campo | Tipo | Clave |
|---|---|---|
| statusid | INTEGER | PK |
| description | VARCHAR(30) | |

### attention
| Campo | Tipo | Clave |
|---|---|---|
| attentionid | INTEGER | PK |
| ticketid | INTEGER | FK → ticket |
| memberid | INTEGER | FK → member |
| typeid | VARCHAR(3) | FK → attentiontype |
| statusid | INTEGER | FK → attentionstatus |

### member
| Campo | Tipo | Clave |
|---|---|---|
| memberid | INTEGER | PK |
| name | VARCHAR(50) | |
| lastname | VARCHAR(50) | |
| identification | VARCHAR(13) | |
| birthdate | DATE | |
| email | VARCHAR(120) | |
| phonenumber | VARCHAR(10) | |
| address | VARCHAR(120) | |
| emergencycontact | VARCHAR(100) | |
| emergencyphone | VARCHAR(10) | |

### payment
| Campo | Tipo | Clave |
|---|---|---|
| paymentid | INTEGER | PK |
| paymentdate | DATETIME | |
| amount | DECIMAL(10,2) | |
| memberid | INTEGER | FK → member |

### membershipstatus
| Campo | Tipo | Clave |
|---|---|---|
| statusid | VARCHAR(3) | PK |
| description | VARCHAR(50) | |

### methodpayment
| Campo | Tipo | Clave |
|---|---|---|
| methodpaymentid | INTEGER | PK |
| description | VARCHAR(50) | |

### membership
| Campo | Tipo | Clave |
|---|---|---|
| membershipid | INTEGER | PK |
| startdate | DATETIME | |
| enddate | DATETIME | |
| planid | INTEGER | FK → plan |
| statusid | VARCHAR(3) | FK → membershipstatus |
| memberid | INTEGER | FK → member |
| methodpaymentid | INTEGER | FK → methodpayment |

### plan
| Campo | Tipo | Clave |
|---|---|---|
| planid | INTEGER | PK |
| planname | VARCHAR(100) | |
| description | VARCHAR(150) | |
| durationmonths | INTEGER | |
| price | DECIMAL(10,2) | |

### benefit
| Campo | Tipo | Clave |
|---|---|---|
| benefitid | INTEGER | PK |
| benefitname | VARCHAR(50) | |
| planid | INTEGER | FK → plan |

### Diagrama de relaciones

```mermaid
erDiagram
    rol ||--o{ user : "rolid"
    userstatus ||--o{ user : "statusid"
    user ||--o{ userdesk : "userid"
    frontdesk ||--o{ userdesk : "deskid"
    frontdesk ||--o{ ticket : "deskid"
    ticket ||--o{ attention : "ticketid"
    member ||--o{ attention : "memberid"
    attentiontype ||--o{ attention : "typeid"
    attentionstatus ||--o{ attention : "statusid"
    member ||--o{ payment : "memberid"
    member ||--o{ membership : "memberid"
    plan ||--o{ membership : "planid"
    membershipstatus ||--o{ membership : "statusid"
    methodpayment ||--o{ membership : "methodpaymentid"
    plan ||--o{ benefit : "planid"
```

---

## Reglas de negocio

Cada punto de atención es manejado por un máximo de 2 usuarios asignados a ese punto, y los 2 usuarios no pueden acceder ni realizar actividades en el punto al mismo tiempo. Para la gestión de turnos existen los usuarios administradores, supervisores, asesores y socios.

- Los usuarios **administradores** pueden crear usuarios supervisores y usuarios asesores.
- Los usuarios **supervisores** se encargan de asignar a los usuarios asesores a los puntos de atención y asignan los turnos por punto.
- Los usuarios **asesores** manejan los turnos y registran la información de los usuarios socios. Si un socio ya se registró, se debe buscar por identificación.

Los usuarios asesores atienden los siguientes procesos:

- Inscripción a un plan de membresía, donde se registran los datos personales del socio, el plan a contratar y la forma de pago.
- Pagos
- Cambio del plan contratado
- Cambio de forma de pago
- Cancelación de la membresía

Los **socios** solo pueden registrarse una vez y se validan por su número de identificación. Los socios registran los siguientes datos:

- Nombres y apellidos
- Identificación
- Fecha de nacimiento
- Correo
- Teléfono
- Dirección
- Nombre y teléfono de un contacto de emergencia

Los **planes de membresía** constan de la siguiente información:

- Nombre del plan
- Descripción del plan
- Beneficios incluidos
- Duración (meses)
- Precio

---

## Backend

Se requiere el desarrollo de una API REST que cumpla con las siguientes especificaciones:

### 1. CRUD de usuarios con las siguientes condiciones

- El usuario administrador puede crear usuarios asesores y usuarios supervisores.
- El usuario supervisor puede agregar usuarios asesores y supervisores, pero un usuario administrador debe aprobar el usuario creado.
- El nombre de usuario debe tener 10 caracteres como mínimo y 24 como máximo.
- El nombre de usuario debe iniciar con una letra y tener al menos 2 números. El único carácter especial permitido es el punto (`.`).
- El nombre de usuario no debe estar duplicado.
- La contraseña debe tener al menos una mayúscula, una minúscula, un número y un carácter especial, mínimo 10 y máximo 30 caracteres.
- La contraseña, identificación y correo de los usuarios deben estar protegidos (cifrados) en la base de datos.

### 2. CRUD de socios con las siguientes especificaciones

- La identificación debe tener solo números, mínimo 10 y máximo 13 dígitos.
- El socio debe tener al menos 16 años cumplidos a la fecha de inscripción.
- La dirección debe tener al menos 15 caracteres y máximo 120.
- El teléfono y el teléfono de emergencia deben tener exactamente 10 dígitos y empezar con `09`.
- El teléfono de emergencia debe ser diferente al teléfono del socio.

### 3. CRUD de turnos con las siguientes especificaciones

- El código del turno debe tener 7 caracteres.
- El código estará conformado por 3 letras mayúsculas y 4 números, con secuencia que se reinicia cada día.
- El código se debe asignar de acuerdo con el tipo de atención (**por ejemplo: `INS0001` – Inscripción, `PAG0001` – Pago de membresía**).

### 4. CRUD de membresías con las siguientes especificaciones

- Si un socio pide el cambio a un plan superior o inferior, la membresía actual cambia de estado (**por ejemplo: `ACT` – Activa, `REE` – Reemplazada**), se crea un nuevo registro con estado de cambio de plan y se mantiene la fecha de fin.
- Si el socio pide la cancelación de la membresía, se actualiza el estado y la fecha de fin.
- Si el socio pide el cambio de forma de pago, se actualiza en la membresía vigente y se registra quién y cuándo realizó el cambio.

### Nota

- Usar patrón de diseño orientado a dominios (DDD) u orientado a capas (Onion Architecture).
- Eliminaciones lógicas.
- Implementar Swagger.
- Usar Entity Framework o Dapper.
- Implementar JWT con claims encriptadas **(Obligatorio)**.
- Usar Stored Procedures o Funciones **(Al menos 1)**.

---

## Frontend

Desarrollar las interfaces mínimas necesarias que permitan realizar un login y posteriormente entrar al dashboard o página principal.

- **Interfaz Login**
  - Debe permitir recuperar la contraseña.
  - Validar que los datos sean ingresados antes de consumir el servicio.
  - Validar datos de entrada.
- **Interfaz de bienvenida**
  - Mostrar una pantalla de bienvenida con los datos del usuario **(TODOS LOS USUARIOS)**.
  - Mostrar el total de turnos atendidos en el día **(SUPERVISOR: LOS QUE ASIGNÓ A SUS ASESORES; ADMINISTRADOR: EL TOTAL GENERAL)**.
  - Para el usuario supervisor, mostrar los usuarios creados pendientes de aprobación.
- **Interfaz Dashboard (SOLO PARA ADMINISTRADOR)**
  - Mostrar indicadores sobre los usuarios (con sesión activa o inactiva, bloqueados, etc.).
  - Mostrar indicadores de puntos de atención, asesores y supervisores, con filtros por fecha.
- **Interfaz de usuario Administrador**
  - Actualizar los campos de los usuarios asesores y supervisores; deberá considerar qué campos son necesarios.
  - Actualizar el estado.
  - Carga masiva de usuarios supervisores y asesores desde un archivo (`.xlsx` o `.csv`).
- **Interfaz de asignación de turnos del usuario supervisor**
- **Interfaz para procesos de atención al socio (SOLO PARA ASESOR)**
- **Interfaz de mantenimiento de socios (SOLO PARA ASESOR)**
  - Actualizar los campos del socio; deberá considerar qué campos son necesarios.
  - Actualizar el estado.
  - Carga masiva de socios desde un archivo (`.xlsx` o `.csv`).
- **⚠️ EL MENÚ DEBE CARGARSE DESDE LA BASE DE DATOS DE ACUERDO AL ROL**
  - El diseño debe estar en un navbar o en un sidebar.

### Consideraciones

- Deberá realizar un desarrollo modularizado **(Obligatorio)**.
- Las rutas deberán llamar a los módulos **(Obligatorio)**.
- Protección de rutas **(Obligatorio)**.
- Debe implementar un interceptor en todas las peticiones del aplicativo, donde deberá adjuntar el JWT, cabeceras y demás datos necesarios para el consumo de los servicios **(Opcional)**.
- Mostrar mensajes de error y de éxito.
- Mostrar un loading o algo similar que le indique al usuario que el sistema está procesando su solicitud.
- Utilizar plantillas de diseño – El de su elección.

---

## Para la entrega

- Dockerizar backend y frontend garantizando su comunicación **(Obligatorio)**.
- Implementar Serilog para los datos de los procesos de actualización, creación y eliminación **(Obligatorio)**.
- Implementar Serilog para los mensajes de error, alertas e inicios de sesión **(Obligatorio)**.
- Adjuntar en una carpeta los skills y prompts utilizados en caso de usar agentes para el desarrollo ("AI").
- Adjuntar link de repositorio con la siguiente estructura de carpetas:
  - `Backend`
  - `Frontend`
- `README.md` de cada proyecto **(Obligatorio)**.
- Adjuntar script de los Stored Procedures o funciones que se usaron.
- Adjuntar archivo de Postman con los CRUD de cada tabla y de las funciones del registro de usuarios y Login.
