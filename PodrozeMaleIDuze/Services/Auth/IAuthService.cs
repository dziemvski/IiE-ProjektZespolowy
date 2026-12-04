using Microsoft.AspNetCore.Identity;
using PodrozeMaleIDuze.Models;
using PodrozeMaleIDuze.Models.ViewModels.PasswordReset;
using PodrozeMaleIDuze.Models.ViewModels.RegisterView;

namespace PodrozeMaleIDuze.Services.Auth;

public interface IAuthService
{
    Task<SignInResult> LoginAsync(LoginViewModel model);
    Task LogoutAsync();
    Task<IdentityResult> RegisterAsync(RegisterViewModel model);
    Task<string?> GeneratePasswordResetTokenAsync(string email);
    Task<IdentityResult> ResetPasswordAsync(ResetPasswordViewModel model);
}
