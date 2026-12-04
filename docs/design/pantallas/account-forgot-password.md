# Recuperar contraseña — handoff
Artboard: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-AccountForgot · Aprobado: sí — usuario, 2026-12-04
REQ: REQ-UI02, REQ-UI03, REQ-UI04, REQ-B24 · Ruta: `/account/forgot-password` (layout `account/`, sin sidebar) · Permiso: anónimo (`anonymousOnlyGuard`)

## Layout
Mismo layout que el Login (`Main`): columna izquierda con logo + formulario centrado (400 px), panel oscuro `#0F1623` a la derecha (oculto ≤ 1024 px). En móvil: barra oscura con logo y formulario a ancho completo. Debajo del formulario, enlace "Volver a iniciar sesión" al login.

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Correo | `vm-form-field` + `vm-input` | `type=email`, icono `ki-sms`, `maxlength=256`, label "Correo electrónico" |
| Enviar | botón primario + `vmBusy` | deshabilitado y con spinner mientras envía |
| Éxito | tarjeta con ícono `ki-sms` | reemplaza al formulario; botón "Reenviar enlace" deshabilitado 60 s |
| Error | alerta `alert-danger` | sólo para fallo de red/servidor (nunca revela si el correo existe) |

## Campos y validaciones
| Campo | Tipo | Reglas (front = back) | Mensaje (clave L) |
|---|---|---|---|
| emailAddress | email | obligatorio, formato email, ≤ 256 | `EmailRequired`, `EmailInvalid` |

Sin petición HTTP si el formulario es inválido (REQ-UI03).

## Estados
vacío: formulario con el campo limpio · carga: botón "Enviando…" + `vm-loading-bar` · error: alerta "No pudimos procesar tu solicitud…" + "Reintentar" · validación: mensaje bajo el campo con borde rojo · éxito: mensaje **neutro** (S-18), mismo resultado exista o no el correo.

## Claves de localización nuevas
| Clave | es-EC | en |
|---|---|---|
| `ForgotPasswordTitle` | ¿Olvidaste tu contraseña? | Forgot your password? |
| `ForgotPasswordIntro` | Ingresa el correo asociado a tu cuenta y te enviaremos un enlace para restablecerla. | Enter the email linked to your account and we will send you a reset link. |
| `SendResetLink` | Enviar enlace | Send link |
| `Sending` | Enviando… | Sending… |
| `CheckYourEmail` | Revisa tu correo | Check your email |
| `ResetLinkSentNeutral` | Si el correo existe y la cuenta está activa, recibirás un enlace para restablecer tu contraseña. El enlace vence en 30 minutos. | If the email exists and the account is active, you will receive a reset link. It expires in 30 minutes. |
| `ResendLinkIn` | Reenviar enlace en {0} | Resend link in {0} |
| `CheckSpamHint` | ¿No te llegó? Revisa la carpeta de spam o solicita otro enlace. | Did not arrive? Check your spam folder or request another link. |
| `BackToLogin` | Volver a iniciar sesión | Back to sign in |
| `EmailRequired` | Ingresa tu correo electrónico. | Enter your email. |
| `EmailInvalid` | Ingresa un correo válido, por ejemplo nombre@empresa.com. | Enter a valid email, e.g. name@company.com. |
| `RequestFailedTryLater` | No pudimos procesar tu solicitud. Intenta nuevamente en unos minutos. | We could not process your request. Try again in a few minutes. |

## Endpoints
| Acción | AppService.Método | DTO |
|---|---|---|
| Pedir enlace | `Account.SendPasswordResetCode` (anónimo, siempre OK) | `SendPasswordResetCodeInput { emailAddress }` |

## Variantes por rol
No aplica (anónimo). Un usuario autenticado que abra la ruta es redirigido a la app.
