using AppVidaSana.Data;
using AppVidaSana.Exceptions;
using AppVidaSana.Exceptions.Account_Profile.ResetPasswordException;
using AppVidaSana.Exceptions.Account_Profile;
using AppVidaSana.KeyToken;
using AppVidaSana.Models.Dtos.Reset_Password_Dtos;
using AppVidaSana.Services.IServices;
using AppVidaSana.Tokens;
using AppVidaSana.ValidationValues;
using Azure;
using Azure.Communication.Email;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using AppVidaSana.Exceptions.Account_Profile.ValidationTimeoutException;
using System.Text.RegularExpressions;

namespace AppVidaSana.Services
{
    public class ResetPassswordService : IResetPassword
    {
        private readonly AppDbContext _bd;

        public ResetPassswordService(AppDbContext bd)
        {
            _bd = bd;
        }
        
        public async Task<string> PasswordResetTokenAsync(EmailDto value, CancellationToken cancellationToken)
        {
            var account = await _bd.Accounts.FirstOrDefaultAsync(e => e.email == value.email, cancellationToken);

            if (account is null) { throw new EmailNotSendException(); }

            Claim[] claims = new Claim[]
            {
                new Claim(ClaimTypes.Name, account.username.ToString()),
                new Claim(ClaimTypes.Email, account.email.ToString()),
                new Claim("typ", "password_reset")
            };

            DateTime durationToken = DateTime.UtcNow.AddMinutes(15);

            var accessToken = GeneratorTokens.Tokens(KeyTokenEnv.GetKeyTokenEnv(), claims, durationToken);

            return accessToken;
        }

        public async Task SendEmailAsync(string email, string resetLink)
        {
            List<string?> errors = new List<string?>();

            try
            {
                EmailClient emailClient = new EmailClient(Environment.GetEnvironmentVariable("EMAIL_API"));
                string emailSenderAddress = Environment.GetEnvironmentVariable("EMAIL_SENDER_ADDRESS");

                await emailClient.SendAsync(
                    WaitUntil.Completed,
                    senderAddress: emailSenderAddress,
                    recipientAddress: email,
                    subject: "Password Reset",
                    htmlContent: $"<html><body><h2>Restablecimiento de contraseña</h2><p>Hola,</p><p>Hemos recibido una solicitud para restablecer la contraseña de tu cuenta.</p><p>Por favor, haz clic en el siguiente enlace para restablecer tu contraseña:</p><p><a href=\"{resetLink}\">Click aquí para restablecer tu contraseña</a></p><p>Si no solicitaste este cambio, por favor ignora este correo.</p><p>Gracias,</p><p>Tu equipo de soporte</p></body></html>",
                    plainTextContent: $"Click the link to reset your password: {resetLink}");
            
            }catch(EmailNotSendException ex)
            {
                errors.Add(ex.Message);
            }

            if (errors.Count > 0) { throw new ValuesInvalidException(errors); }
        }

        public async Task<bool> ResetPasswordAsync(ResetPasswordDto values, CancellationToken cancellationToken)
        {
            var principal = await GeneratorTokens.GetPrincipalFromToken(values.token, KeyTokenEnv.GetKeyTokenEnv());

            var usernameClaimType = principal.FindFirst(ClaimTypes.Name)?.Value;

            var emailClaimType = principal.FindFirst(ClaimTypes.Email)?.Value;

            if (values.password != values.confirmPassword) { throw new ComparedPasswordException(); }

            var purpose = principal.FindFirst("typ")?.Value;
            if (purpose != "password_reset")
                throw new UnstoredValuesException();

            List<string?> errors = new List<string?>();

            try
            {
                string verifyStatusPassword = verifyPassword(values.password);

                if (verifyStatusPassword != "") { errors.Add(verifyStatusPassword); }

            }
            catch (PasswordValidationTimeoutException ex)
            {
                errors.Add(ex.Message);
            }

            if (errors.Count > 0) { throw new ValuesInvalidException(errors); }

            var account = await _bd.Accounts.FirstOrDefaultAsync(u => u.username == usernameClaimType
                                                                 && u.email == emailClaimType, cancellationToken);

            if (account is null) { return false; }
            
            account.password = BCrypt.Net.BCrypt.HashPassword(values.confirmPassword);

            ValidationValuesDB.ValidationValues(account);

            if (!Save()) { throw new UnstoredValuesException(); }

            return true;
        }

        public bool Save()
        {
            try
            {
                return _bd.SaveChanges() >= 0;
            }
            catch (Exception)
            {
                return false;

            }
        }

        private static string verifyPassword(string password)
        {
            try
            {
                if (password.Length < 8)
                {
                    return "La contraseña debe tener al menos 8 caracteres.";
                }

                if (!RegexPatterns.RegexPatterns.Passwordregex.IsMatch(password))
                {
                    return "La contraseña debe contener al menos un número, una letra minúscula o letra mayúscula y un carácter alfanumérico.";
                }

                return "";
            }
            catch (RegexMatchTimeoutException)
            {
                throw new PasswordValidationTimeoutException();
            }
        }
    }
}
