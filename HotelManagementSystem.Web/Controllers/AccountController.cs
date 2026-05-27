using System.Security.Claims;
using System.Security.Cryptography;
using System.Net;
using System.Net.Mail;
using HotelManagementSystem.Application.Security;
using HotelManagementSystem.Infrastructure.Data;
using HotelManagementSystem.Web.Infrastructure;
using HotelManagementSystem.Web.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Controllers;

public sealed class AccountController(HotelDbContext context) : Controller
{
    private const string SmtpServerKey = "PasswordEmail:SmtpServer";
    private const string SmtpPortKey = "PasswordEmail:Port";
    private const string SmtpSenderEmailKey = "PasswordEmail:SenderEmail";
    private const string SmtpSenderPasswordKey = "PasswordEmail:SenderPassword";
    private const string SmtpEnableSslKey = "PasswordEmail:EnableSsl";
    private const string OtpSubjectKey = "PasswordEmail:OtpSubject";
    private const string OtpBodyKey = "PasswordEmail:OtpBody";
    private const string DefaultOtpBody = """
        Dear {FullName},

        Your password reset OTP is {Otp}.
        This OTP is valid for 10 minutes.

        If you did not request this password reset, contact the administrator.
        """;

    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        return View(await BuildLoginViewModelAsync(returnUrl));
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Users = await GetActiveUserOptionsAsync();
            return View(model);
        }

        var user = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserName == model.UserName && item.IsActive);

        if (user is null || !PasswordHashService.VerifyPassword(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            model.Users = await GetActiveUserOptionsAsync();
            return View(model);
        }

        if (PasswordPolicy.IsExpired(user.PasswordChangedAt))
        {
            ModelState.AddModelError(string.Empty, "Your password has expired. Use forgot password to reset it.");
            model.Users = await GetActiveUserOptionsAsync();
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.GivenName, user.FullName),
            new(ClaimTypes.Role, user.Role)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        return LocalRedirect(string.IsNullOrWhiteSpace(model.ReturnUrl) ? Url.Action("Index", "Dashboard")! : model.ReturnUrl);
    }

    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestPasswordReset(string userName, string newPassword, string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            TempData["ResetError"] = "Select username.";
            TempData["ShowForgotModal"] = true;
            return RedirectToAction(nameof(Login));
        }

        if (newPassword != confirmPassword)
        {
            TempData["ResetError"] = "New password and confirm password do not match.";
            TempData["ResetUserName"] = userName;
            TempData["ShowForgotModal"] = true;
            return RedirectToAction(nameof(Login));
        }

        if (!PasswordPolicy.IsValid(newPassword))
        {
            TempData["ResetError"] = PasswordPolicy.Description;
            TempData["ResetUserName"] = userName;
            TempData["ShowForgotModal"] = true;
            return RedirectToAction(nameof(Login));
        }

        var user = await context.Users.FirstOrDefaultAsync(item => item.UserName == userName && item.IsActive);
        if (user is null || string.IsNullOrWhiteSpace(user.Email))
        {
            TempData["ResetError"] = "Registered email address is not available for this user.";
            TempData["ResetUserName"] = userName;
            TempData["ShowForgotModal"] = true;
            return RedirectToAction(nameof(Login));
        }

        var settings = await LoadPasswordEmailSettingsAsync();
        if (!settings.IsConfigured)
        {
            TempData["ResetError"] = "Password email settings are not configured. Contact administrator.";
            TempData["ResetUserName"] = userName;
            TempData["ShowForgotModal"] = true;
            return RedirectToAction(nameof(Login));
        }

        var otp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        user.PendingPasswordHash = PasswordHashService.HashPassword(newPassword);
        user.PasswordResetOtpHash = PasswordHashService.HashPassword(otp);
        user.PasswordResetOtpExpiresAt = DateTime.UtcNow.AddMinutes(10);

        try
        {
            await SendPasswordOtpAsync(settings, user.Email, user.FullName, user.UserName, otp);
            await context.SaveChangesAsync();
            TempData["ResetMessage"] = "OTP sent to registered email address.";
            TempData["ResetUserName"] = userName;
            TempData["ShowOtpModal"] = true;
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException)
        {
            user.PendingPasswordHash = null;
            user.PasswordResetOtpHash = null;
            user.PasswordResetOtpExpiresAt = null;
            await context.SaveChangesAsync();
            TempData["ResetError"] = $"Unable to send OTP email: {ex.Message}";
            TempData["ResetUserName"] = userName;
            TempData["ShowForgotModal"] = true;
        }

        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPasswordReset(string userName, string otp)
    {
        var user = await context.Users.FirstOrDefaultAsync(item => item.UserName == userName && item.IsActive);
        if (user is null ||
            string.IsNullOrWhiteSpace(user.PendingPasswordHash) ||
            string.IsNullOrWhiteSpace(user.PasswordResetOtpHash) ||
            user.PasswordResetOtpExpiresAt is null)
        {
            TempData["ResetError"] = "Password reset request was not found. Start again.";
            TempData["ResetUserName"] = userName;
            TempData["ShowForgotModal"] = true;
            return RedirectToAction(nameof(Login));
        }

        if (user.PasswordResetOtpExpiresAt < DateTime.UtcNow)
        {
            ClearPasswordReset(user);
            await context.SaveChangesAsync();
            TempData["ResetError"] = "OTP expired. Start again.";
            TempData["ResetUserName"] = userName;
            TempData["ShowForgotModal"] = true;
            return RedirectToAction(nameof(Login));
        }

        if (string.IsNullOrWhiteSpace(otp) || !PasswordHashService.VerifyPassword(otp.Trim(), user.PasswordResetOtpHash))
        {
            TempData["ResetError"] = "Invalid OTP.";
            TempData["ResetUserName"] = userName;
            TempData["ShowOtpModal"] = true;
            return RedirectToAction(nameof(Login));
        }

        user.PasswordHash = user.PendingPasswordHash;
        user.PasswordChangedAt = DateTime.UtcNow;
        ClearPasswordReset(user);
        await context.SaveChangesAsync();

        TempData["ResetMessage"] = "Password changed successfully. Sign in with your new password.";
        return RedirectToAction(nameof(Login));
    }

    private async Task<LoginViewModel> BuildLoginViewModelAsync(string? returnUrl)
    {
        return new LoginViewModel
        {
            ReturnUrl = returnUrl,
            Users = await GetActiveUserOptionsAsync()
        };
    }

    private async Task<List<SelectListItem>> GetActiveUserOptionsAsync()
    {
        return await context.Users
            .AsNoTracking()
            .Where(user => user.IsActive)
            .OrderBy(user => user.FullName)
            .Select(user => new SelectListItem
            {
                Value = user.UserName,
                Text = $"{user.FullName} ({user.UserName})"
            })
            .ToListAsync();
    }

    private async Task<PasswordEmailSettings> LoadPasswordEmailSettingsAsync()
    {
        var values = await context.ApplicationSettings
            .AsNoTracking()
            .Where(setting => setting.Key.StartsWith("PasswordEmail:"))
            .ToDictionaryAsync(setting => setting.Key, setting => setting.Value);

        return new PasswordEmailSettings(
            values.GetValueOrDefault(SmtpServerKey) ?? string.Empty,
            int.TryParse(values.GetValueOrDefault(SmtpPortKey), out var port) ? port : 587,
            values.GetValueOrDefault(SmtpSenderEmailKey) ?? string.Empty,
            values.GetValueOrDefault(SmtpSenderPasswordKey) ?? string.Empty,
            !bool.TryParse(values.GetValueOrDefault(SmtpEnableSslKey), out var enableSsl) || enableSsl,
            values.GetValueOrDefault(OtpSubjectKey) ?? "Password reset OTP",
            values.GetValueOrDefault(OtpBodyKey) ?? DefaultOtpBody);
    }

    private static async Task SendPasswordOtpAsync(PasswordEmailSettings settings, string recipientEmail, string fullName, string userName, string otp)
    {
        using var message = new MailMessage
        {
            From = new MailAddress(settings.SenderEmail),
            Subject = settings.OtpSubject,
            Body = BuildOtpBody(settings.OtpBody, fullName, userName, otp),
            IsBodyHtml = false
        };
        message.To.Add(recipientEmail);

        using var client = new SmtpClient(settings.SmtpServer, settings.Port)
        {
            EnableSsl = settings.EnableSsl,
            Credentials = new NetworkCredential(settings.SenderEmail, settings.SenderPassword)
        };
        await client.SendMailAsync(message);
    }

    private static string BuildOtpBody(string bodyTemplate, string fullName, string userName, string otp)
    {
        return bodyTemplate
            .Replace("{FullName}", fullName, StringComparison.OrdinalIgnoreCase)
            .Replace("{UserName}", userName, StringComparison.OrdinalIgnoreCase)
            .Replace("{Otp}", otp, StringComparison.OrdinalIgnoreCase);
    }

    private static void ClearPasswordReset(HotelManagementSystem.Domain.Entities.ApplicationUser user)
    {
        user.PendingPasswordHash = null;
        user.PasswordResetOtpHash = null;
        user.PasswordResetOtpExpiresAt = null;
    }

    private sealed record PasswordEmailSettings(
        string SmtpServer,
        int Port,
        string SenderEmail,
        string SenderPassword,
        bool EnableSsl,
        string OtpSubject,
        string OtpBody)
    {
        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(SmtpServer) &&
            !string.IsNullOrWhiteSpace(SenderEmail) &&
            !string.IsNullOrWhiteSpace(SenderPassword);
    }
}
