/**
 * Reglas de nombre de usuario y contraseña de la prueba.
 * Espejo de UserValidationRules.cs en el backend: mantener ambos en sincronía.
 */
export const USER_NAME_MIN_LENGTH = 10;
export const USER_NAME_MAX_LENGTH = 24;
/** Inicia con letra, al menos 2 números y sólo se permite el punto como carácter especial. */
export const USER_NAME_PATTERN = '^(?=(?:[^0-9]*[0-9]){2})[A-Za-z][A-Za-z0-9.]{9,23}$';

export const PASSWORD_MIN_LENGTH = 10;
export const PASSWORD_MAX_LENGTH = 30;
/** Al menos una mayúscula, una minúscula, un número y un carácter especial; sin espacios. */
export const PASSWORD_PATTERN = '^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^A-Za-z0-9\\s])\\S{10,30}$';

export interface PasswordRequirement {
    /** Clave de localización del requisito. */
    key: string;
    met: boolean;
}

/** Evalúa cada requisito por separado para mostrarlos como checklist. */
export function evaluatePasswordRequirements(password: string | undefined): PasswordRequirement[] {
    const value = password ?? '';
    return [
        { key: 'PasswordRuleLength', met: value.length >= PASSWORD_MIN_LENGTH && value.length <= PASSWORD_MAX_LENGTH && !/\s/.test(value) },
        { key: 'PasswordRuleUppercase', met: /[A-Z]/.test(value) },
        { key: 'PasswordRuleLowercase', met: /[a-z]/.test(value) },
        { key: 'PasswordRuleNumber', met: /[0-9]/.test(value) },
        { key: 'PasswordRuleSpecial', met: /[^A-Za-z0-9\s]/.test(value) }
    ];
}

/**
 * Genera una contraseña aleatoria que cumple las reglas (usada al restablecer contraseñas).
 */
export function generatePassword(length = 14): string {
    const upper = 'ABCDEFGHJKLMNPQRSTUVWXYZ';
    const lower = 'abcdefghijkmnopqrstuvwxyz';
    const digits = '23456789';
    const special = '!@#$%*-_.?';
    const all = upper + lower + digits + special;
    const pick = (chars: string) => chars[crypto.getRandomValues(new Uint32Array(1))[0] % chars.length];

    const chars = [pick(upper), pick(lower), pick(digits), pick(special)];
    while (chars.length < length) {
        chars.push(pick(all));
    }

    // Mezcla Fisher–Yates
    for (let i = chars.length - 1; i > 0; i--) {
        const j = crypto.getRandomValues(new Uint32Array(1))[0] % (i + 1);
        [chars[i], chars[j]] = [chars[j], chars[i]];
    }
    return chars.join('');
}
