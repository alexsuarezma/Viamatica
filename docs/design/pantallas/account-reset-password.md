# Restablecer contraseña — handoff
Artboard: https://claude.ai/artifact/SiHAir2bs5NXpYQY3va9a2#artboard-AccountForgot (sección "Restablecer contraseña") · Aprobado: sí — usuario, 2026-12-04
REQ: REQ-UI02 CA2/CA3, REQ-B06, REQ-B24, REQ-UI03/04 · Ruta: `/account/reset-password?userId=…&resetCode=…` · Permiso: anónimo

## Layout
Layout de login. Tarjeta/columna de 400–420 px: título, dos campos de contraseña, lista de requisitos entre ambos, botón primario. Estados de resultado (éxito, enlace inválido) reemplazan el formulario.

## Componentes
| Zona | Componente | Inputs / notas |
|---|---|---|
| Nueva contraseña | `vm-form-field` + `vm-input` (`type=password`, icono `ki-lock`) | validador `VmValidators.password` |
| Confirmación | `vm-form-field` + `vm-input` | validador `matchField('password')` |
| Requisitos | `vm-password-requirements` | `[password]`; 6 ítems: 10–30 caracteres, mayúscula, minúscula, número, carácter especial, sin espacios |
| Guardar | botón primario + `vmBusy` | deshabilitado hasta cumplir todos los requisitos y coincidir |
| Éxito | tarjeta + `VmNotifyService.success` | botón "Ir a iniciar sesión" |

## Campos y validaciones
| Campo | Tipo | Reglas (front = back) | Mensaje (clave L) |
|---|---|---|---|
| password | password | 10–30, mayúscula, minúscula, número, especial, sin espacios (`UserValidationRules`) | `PasswordRulesMessage` |
| confirmPassword | password | igual a `password` | `PasswordsDoNotMatch` |
| userId / resetCode | query | obligatorios; si faltan → estado "enlace no válido" | `InvalidPasswordResetCode` |

## Estados
vacío: campos limpios con la lista de requisitos en gris · carga: "Guardando…" con campos deshabilitados · error servidor: alerta con `PasswordRulesMessage` o `InvalidPasswordResetCode` · validación: borde rojo + mensaje; botón deshabilitado · éxito: "Contraseña actualizada" (se cierran las sesiones abiertas) + toast · enlace vencido/usado: pantalla con CTA "Solicitar un enlace nuevo" → `forgot-password`.

## Claves de localización nuevas
| Clave | es-EC | en |
|---|---|---|
| `ResetPasswordTitle` | Crea tu nueva contraseña | Create your new password |
| `ResetPasswordForAccount` | Para la cuenta {0}. Debe cumplir todos los requisitos. | For account {0}. It must meet all requirements. |
| `NewPassword` | Nueva contraseña | New password |
| `ConfirmPassword` | Confirmar contraseña | Confirm password |
| `PasswordsDoNotMatch` | Las contraseñas no coinciden. | Passwords do not match. |
| `SavePassword` | Guardar contraseña | Save password |
| `Saving` | Guardando… | Saving… |
| `PasswordUpdatedTitle` | Contraseña actualizada | Password updated |
| `PasswordUpdatedBody` | Ya puedes iniciar sesión con tu nueva contraseña. Cerramos tus sesiones abiertas por seguridad. | You can now sign in. We closed your open sessions for security. |
| `PasswordResetSuccess` | Contraseña restablecida correctamente | Password reset successfully |
| `ResetLinkInvalidTitle` | El enlace ya no es válido | The link is no longer valid |
| `ResetLinkInvalidBody` | Venció (30 minutos) o ya se usó. Solicita uno nuevo para continuar. | It expired (30 minutes) or was already used. Request a new one. |
| `RequestNewLink` | Solicitar un enlace nuevo | Request a new link |
| `GoToLogin` | Ir a iniciar sesión | Go to sign in |

(`PasswordRulesMessage` e `InvalidPasswordResetCode` ya existen en el contrato.)

## Endpoints
| Acción | AppService.Método | DTO |
|---|---|---|
| Restablecer | `Account.ResetPassword` | `ResetPasswordInput { userId, resetCode, password }` → `ResetPasswordOutput { canLogin, userName }` |

## Variantes por rol
No aplica (anónimo).
