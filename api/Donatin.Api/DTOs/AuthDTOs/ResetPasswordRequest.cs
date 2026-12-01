using System.ComponentModel.DataAnnotations;

namespace Donatin.Api.DTOs.AuthDTOs;

// POST /auth/reset-password (RF03): e-mail e código vêm do link enviado por e-mail
public record ResetPasswordRequest(
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "Formato de e-mail inválido.")]
    string Email,

    [Required(ErrorMessage = "O link de redefinição é inválido.")]
    string Token,

    // mesmas regras da senha do cadastro (RegisterRequest)
    [Required(ErrorMessage = "A senha é obrigatória.")]
    [MinLength(8, ErrorMessage = "A senha deve ter pelo menos 8 caracteres.")]
    [RegularExpression(@"^(?=.*[A-Z])(?=.*[!@#$%^&*(),.? ""':{}|<>]).*$", ErrorMessage = "A senha deve conter pelo menos uma letra maiúscula e um caractere especial.")]
    string NewPassword
);
