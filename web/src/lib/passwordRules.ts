import { z } from 'zod'

// mesmas regras do back (RegisterRequest e ResetPasswordRequest): cadastro e nova senha (RF03)
export const passwordSchema = z.string()
  .min(8, 'A senha deve ter pelo menos 8 caracteres.')
  .regex(/^(?=.*[A-Z])(?=.*[!@#$%^&*(),.? "':{}|<>]).*$/, 'Inclua uma letra maiúscula e um caractere especial.')
