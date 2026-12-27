using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.ComponentModel.DataAnnotations;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc;
using AdminPanelRepoSharp.Models;
using AdminPanelRepoSharp.Data;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using AdminPanelRepoSharp.Services;
using System.Security.Cryptography;

namespace AdminPanelRepoSharp.Controllers;

public class AuthController : Controller
{
    public readonly AppDbContext _context;

    private readonly PasswordHasher<User> _passwordHasher;
    private readonly EmailQueue _emailQueue;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        AppDbContext context,
        PasswordHasher<User> passwordHasher,
        EmailQueue emailQueue,
        ILogger<AuthController> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _emailQueue = emailQueue;
        _logger = logger;
    }



    private async Task<bool> VerifyHash(User user, string hash, string plain_password, CancellationToken cancellationToken)
    {
        PasswordVerificationResult res;
        try
        {
            res = _passwordHasher.VerifyHashedPassword(user, hash, plain_password);
        }
        catch (FormatException ex)
        {
            // Nota bene: legacy corrupt or plaintext records must never crash login.
            _logger.LogWarning(ex, "Invalid stored password format for user {UserId}.", user.Id);
            return false;
        }

        switch (res)
        {
            case PasswordVerificationResult.Failed:
                return false;

            case PasswordVerificationResult.SuccessRehashNeeded:
                // Note: password is valid, but uses older parameters/format.
                // Rehash and persist the updated hash.
                user.Password = _passwordHasher.HashPassword(user, plain_password);
                await _context.SaveChangesAsync(cancellationToken);
                return true;

            case PasswordVerificationResult.Success:
                return true;

            default:
                return false;
        }
    }

    private async Task<IActionResult> UserSignIn(User user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Email, user.Email),
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        // IMPORTANT: UserController.Index is the actual user table page.
        return RedirectToAction("Index", "User");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login()
    {
        return View();
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string email, string password, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            TempData["ErrorMessage"] = "Email and password are required.";
            return RedirectToAction(nameof(Login));
        }

        var mail = email.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == mail, cancellationToken);

        if (user == null)
        {
            TempData["ErrorMessage"] = "Incorrect email or password.";
            return RedirectToAction(nameof(Login));
        }

        if (!await VerifyHash(user, user.Password, password, cancellationToken))
        {
            TempData["ErrorMessage"] = "Incorrect email or password.";
            return RedirectToAction(nameof(Login));
        }

        if (user.Status == UserStatus.Blocked)
        {
            TempData["ErrorMessage"] = "Your account is blocked and cannot log in.";
            return RedirectToAction(nameof(Login));
        }

        user.LastLogin = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return await UserSignIn(user);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> VerifyEmail(string? token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            TempData["ErrorMessage"] = "Verification link is invalid or expired.";
            return RedirectToAction(nameof(Login));
        }

        var verification = await _context.EmailV
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Token == token.Trim(), cancellationToken);

        if (verification == null)
        {
            TempData["ErrorMessage"] = "Verification link is invalid or expired.";
            return RedirectToAction(nameof(Login));
        }

        if (verification.ExpiresAt <= DateTime.UtcNow)
        {
            _context.EmailV.Remove(verification);
            await _context.SaveChangesAsync(cancellationToken);
            TempData["ErrorMessage"] = "Verification link has expired.";
            return RedirectToAction(nameof(Login));
        }

        var user = verification.User;
        if (user == null)
        {
            _context.EmailV.Remove(verification);
            await _context.SaveChangesAsync(cancellationToken);
            TempData["ErrorMessage"] = "The account linked to this verification link no longer exists.";
            return RedirectToAction(nameof(Login));
        }

        if (user.Status == UserStatus.Blocked)
        {
            TempData["WarningMessage"] = "Your email was verified, but your account is blocked and remains blocked.";
        }
        else if (user.Status == UserStatus.Unverified)
        {
            user.Status = UserStatus.Active;
            TempData["SuccessMessage"] = "Email verified successfully. You can now log in.";
        }
        else
        {
            TempData["SuccessMessage"] = "Your email is already verified.";
        }

        _context.EmailV.Remove(verification);
        await _context.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Register(
        string name,
        string surname,
        string email,
        string password,
        string confirm_password,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(surname) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrEmpty(password) ||
            string.IsNullOrEmpty(confirm_password))
        {
            TempData["ErrorMessage"] = "All fields are required.";
            return RedirectToAction(nameof(Register));
        }

        if (password != confirm_password)
        {
            TempData["ErrorMessage"] = "Password fields have to match.";
            return RedirectToAction(nameof(Register));
        }

        var mail = email.Trim().ToLowerInvariant();
        if (!new EmailAddressAttribute().IsValid(mail))
        {
            TempData["ErrorMessage"] = "Please enter a valid email address.";
            return RedirectToAction(nameof(Register));
        }

        if (await _context.Users.AnyAsync(u => u.Email == mail, cancellationToken))
        {
            TempData["ErrorMessage"] = "A user with this email already exists.";
            return RedirectToAction(nameof(Register));
        }

        var user = new User
        {
            Name = $"{name.Trim()} {surname.Trim()}".Trim(),
            Email = mail,
            Password = string.Empty,
            Status = UserStatus.Unverified,
            LastLogin = DateTime.UtcNow
        };

        user.Password = _passwordHasher.HashPassword(user, password);

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var verification = new EmailVerification
        {
            Token = token,
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            User = user
        };

        _context.Users.Add(user);
        _context.EmailV.Add(verification);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Registration conflicted with an existing unique email {Email}.", mail);
            TempData["ErrorMessage"] = "A user with this email already exists.";
            return RedirectToAction(nameof(Register));
        }

        await QueueVerificationEmailAsync(user.Email, token, cancellationToken);

        TempData["SuccessMessage"] = "Account created successfully. You can log in now; a verification link was sent to your email.";
        return RedirectToAction(nameof(Login));
    }

    private async Task QueueVerificationEmailAsync(string email, string token, CancellationToken cancellationToken)
    {
        var link = Url.Action(
            action: nameof(VerifyEmail),
            controller: "Auth",
            values: new { token },
            protocol: Request.Scheme) ?? string.Empty;

        var safeLink = HtmlEncoder.Default.Encode(link);
        var body = $"<p>Welcome to Admin Panel.</p><p><a href=\"{safeLink}\">Verify your email address</a></p><p>This link expires in 24 hours.</p>";

        try
        {
            await _emailQueue.EnqueueAsync(new EmailMessage(email, "Verify your account", body), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Could not enqueue verification email for {Email}.", email);
        }
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
