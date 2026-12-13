using System.ComponentModel.DataAnnotations;
namespace GoSound.ViewModels;
public class RegisterForm {
 [Required, StringLength(80, MinimumLength=2), Display(Name="Име")] public string DisplayName {get;set;} = "";
 [Required, EmailAddress, StringLength(256)] public string Email {get;set;} = "";
 [Required, StringLength(100, MinimumLength=8), DataType(DataType.Password), Display(Name="Парола")] public string Password {get;set;} = "";
 [Compare(nameof(Password)), DataType(DataType.Password), Display(Name="Повтори паролата")] public string ConfirmPassword {get;set;} = "";
 [Display(Name="Искам да публикувам като автор")] public bool IsCreator {get;set;}
}
public class LoginForm {
 [Required, EmailAddress] public string Email {get;set;} = "";
 [Required, DataType(DataType.Password), Display(Name="Парола")] public string Password {get;set;} = "";
 public string? ReturnUrl {get;set;}
}
