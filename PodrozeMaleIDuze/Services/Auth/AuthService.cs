using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Models;
using PodrozeMaleIDuze.Models.Entities;
using PodrozeMaleIDuze.Models.ViewModels.PasswordReset;
using PodrozeMaleIDuze.Models.ViewModels.RegisterView;

namespace PodrozeMaleIDuze.Services.Auth;

public class AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : IAuthService
{
    public async Task<SignInResult> LoginAsync(LoginViewModel model)
    {
        var user = await userManager.FindByEmailAsync(model.Email);

        if (user is null)
            return SignInResult.Failed;

        return await signInManager.PasswordSignInAsync(
            user, model.Password, model.RememberMe, lockoutOnFailure: true);
    }

    public async Task LogoutAsync()
    {
        await signInManager.SignOutAsync();
    }

    public async Task<IdentityResult> RegisterAsync(RegisterViewModel model)
    {
        var user = new ApplicationUser
        {
            UserName = model.UserName.Trim(),
            Email = model.Email.Trim(),
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            DateOfBirth = DateOnly.FromDateTime(model.DateOfBirth!.Value)
        };

        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
            return createResult;

        var roleResult = await userManager.AddToRoleAsync(user, Roles.User);
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return roleResult;
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        return IdentityResult.Success;
    }

    public async Task<string?> GeneratePasswordResetTokenAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null)
            return null;

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        return WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
    }

    public async Task<IdentityResult> ResetPasswordAsync(ResetPasswordViewModel model)
    {
        var user = await userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null)
            return IdentityResult.Success;

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token));
        }
        catch (FormatException)
        {
            return IdentityResult.Failed(userManager.ErrorDescriber.InvalidToken());
        }

        return await userManager.ResetPasswordAsync(user, token, model.Password);
    }
}
