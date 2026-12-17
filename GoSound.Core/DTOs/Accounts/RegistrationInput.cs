namespace GoSound.Core.DTOs.Accounts;

public record RegistrationInput(string DisplayName, string Email, string Password, bool IsCreator);
public record RegistrationResult(string? UserId, IEnumerable<string> Errors);
