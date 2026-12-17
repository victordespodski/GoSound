namespace GoSound.Core.Services.Interfaces;

public interface IRegistrationService
{
    Task<RegistrationResult> RegisterAsync(RegistrationInput form);
}
