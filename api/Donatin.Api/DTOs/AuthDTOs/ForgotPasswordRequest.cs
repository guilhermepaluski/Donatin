using System.ComponentModel.DataAnnotations;

namespace Donatin.Api.DTOs.AuthDTOs;

// POST /auth/forgot-password (RF03)
public record ForgotPasswordRequest(
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "Formato de e-mail inválido.")]
    string Email
);
