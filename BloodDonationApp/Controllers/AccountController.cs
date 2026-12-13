using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using BloodDonationApp.Core.Interfaces;
using BloodDonationApp.Models;
using BloodDonationApp.Data;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BloodDonationApp.Controllers
{
    [EnableRateLimiting("LoginPolicy")]
    public class AccountController : Controller
    {
        private readonly IDonorRepository _donorRepository;
        private readonly IRepository<Admin> _adminRepository;
        private readonly IRepository<PasswordResetToken> _tokenRepository;
        private readonly IRepository<Hospital> _hospitalRepository;
        private readonly IRepository<BloodBank> _bloodBankRepository;

        public AccountController(
            IDonorRepository donorRepository,
            IRepository<Admin> adminRepository,
            IRepository<PasswordResetToken> tokenRepository,
            IRepository<Hospital> hospitalRepository,
            IRepository<BloodBank> bloodBankRepository)
        {
            _donorRepository = donorRepository;
            _adminRepository = adminRepository;
            _tokenRepository = tokenRepository;
            _hospitalRepository = hospitalRepository;
            _bloodBankRepository = bloodBankRepository;
        }

        [HttpGet]
        public IActionResult Login()
        {
            // Default login view with role selector
            return View();
        }

        [HttpGet]
        public IActionResult AdminLogin()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role == "Admin") return RedirectToAction("Index", "Admin");
            if (role == "User") return RedirectToAction("Dashboard", "Donor");
            if (role == "Hospital") return RedirectToAction("Dashboard", "Hospital");
            if (role == "BloodBank") return RedirectToAction("Dashboard", "BloodBank");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminLogin(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ModelState.AddModelError("", "Email and password are required.");
                return View();
            }

            try
            {
                var admins = await _adminRepository.FindAsync(a => a.Email.ToLower() == email.ToLower());
                var admin = admins.FirstOrDefault();

                if (admin != null && PasswordHasher.Verify(password, admin.Password, out bool needsRehash))
                {
                    if (needsRehash)
                    {
                        admin.Password = PasswordHasher.HashPassword(password);
                    }

                    HttpContext.Session.SetString("UserRole", "Admin");
                    HttpContext.Session.SetString("AdminRole", admin.Role);
                    HttpContext.Session.SetString("AdminId", admin.Id.ToString());
                    HttpContext.Session.SetString("AdminName", admin.Name);
                    HttpContext.Session.SetString("UserName", admin.Name);
                    HttpContext.Session.SetString("UserEmail", admin.Email);
                    HttpContext.Session.SetString("LastActivityAt", DateTime.UtcNow.ToString("o"));

                    admin.LastLogin = DateTime.Now;
                    _adminRepository.Update(admin);
                    await _adminRepository.SaveChangesAsync();

                    return RedirectToAction("Index", "Admin");
                }

                ModelState.AddModelError("", "Invalid Admin credentials.");
                return View();
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Database error during admin login attempt for {Email}", email);
                TempData["ErrorMessage"] = "A database error occurred during login. Please try again later.";
                return RedirectToAction("Error", "Home");
            }
        }

        [HttpGet]
        public IActionResult UserLogin()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role == "Admin") return RedirectToAction("Index", "Admin");
            if (role == "User") return RedirectToAction("Dashboard", "Donor");
            if (role == "Hospital") return RedirectToAction("Dashboard", "Hospital");
            if (role == "BloodBank") return RedirectToAction("Dashboard", "BloodBank");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UserLogin(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ModelState.AddModelError("", "Email and password are required.");
                return View();
            }

            try
            {
                var donor = await _donorRepository.GetDonorByEmailAsync(email);
                if (donor != null && PasswordHasher.Verify(password, donor.Password, out bool needsRehash))
                {
                    if (needsRehash)
                    {
                        donor.Password = PasswordHasher.HashPassword(password);
                        _donorRepository.Update(donor);
                        await _donorRepository.SaveChangesAsync();
                    }

                    HttpContext.Session.SetString("UserRole", "User");
                    HttpContext.Session.SetString("UserName", donor.Name);
                    HttpContext.Session.SetString("UserEmail", donor.Email);
                    HttpContext.Session.SetString("UserId", donor.Id.ToString());
                    HttpContext.Session.SetString("UserBloodType", donor.BloodType);
                    HttpContext.Session.SetString("LastActivityAt", DateTime.UtcNow.ToString("o"));
                    return RedirectToAction("Dashboard", "Donor");
                }

                ModelState.AddModelError("", "Invalid credentials. Please enter your registered Email and Password.");
                return View();
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Database error during user login attempt for {Email}", email);
                TempData["ErrorMessage"] = "A database error occurred during login. Please try again later.";
                return RedirectToAction("Error", "Home");
            }
        }

        // ==================== HOSPITAL LOGIN & REGISTER ====================

        [HttpGet]
        public IActionResult HospitalLogin()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role == "Hospital") return RedirectToAction("Dashboard", "Hospital");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HospitalLogin(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ModelState.AddModelError("", "Email and password are required.");
                return View();
            }

            try
            {
                var hospitals = await _hospitalRepository.FindAsync(h => h.Email.ToLower() == email.ToLower());
                var hospital = hospitals.FirstOrDefault();

                if (hospital != null && PasswordHasher.Verify(password, hospital.Password, out bool needsRehash))
                {
                    if (needsRehash)
                    {
                        hospital.Password = PasswordHasher.HashPassword(password);
                        hospital.UpdatedAt = DateTime.UtcNow;
                        _hospitalRepository.Update(hospital);
                        await _hospitalRepository.SaveChangesAsync();
                    }

                    HttpContext.Session.SetString("UserRole", "Hospital");
                    HttpContext.Session.SetString("HospitalId", hospital.Id.ToString());
                    HttpContext.Session.SetString("UserId", hospital.Id.ToString());
                    HttpContext.Session.SetString("HospitalName", hospital.Name);
                    HttpContext.Session.SetString("UserName", hospital.Name);
                    HttpContext.Session.SetString("UserEmail", hospital.Email);
                    HttpContext.Session.SetString("LastActivityAt", DateTime.UtcNow.ToString("o"));

                    return RedirectToAction("Dashboard", "Hospital");
                }

                ModelState.AddModelError("", "Invalid credentials for Hospital account.");
                return View();
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Database error during hospital login attempt for {Email}", email);
                TempData["ErrorMessage"] = "A database error occurred during login. Please try again later.";
                return RedirectToAction("Error", "Home");
            }
        }

        [HttpGet]
        public IActionResult HospitalRegister()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HospitalRegister(Hospital model, string confirmPassword)
        {
            if (string.IsNullOrEmpty(model.Password) || model.Password.Length < 8)
            {
                ModelState.AddModelError("Password", "Password must be at least 8 characters long.");
            }

            if (model.Password != confirmPassword)
            {
                ModelState.AddModelError("confirmPassword", "Passwords do not match.");
            }

            try
            {
                var existing = await _hospitalRepository.FindAsync(h => h.Email.ToLower() == model.Email.ToLower());
                if (existing.Any())
                {
                    ModelState.AddModelError("Email", "A hospital with this email is already registered.");
                }

                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                model.Password = PasswordHasher.HashPassword(model.Password);
                model.CreatedAt = DateTime.UtcNow;
                model.UpdatedAt = DateTime.UtcNow;

                await _hospitalRepository.AddAsync(model);
                await _hospitalRepository.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Hospital '{model.Name}' registered successfully! You may now log in.";
                return RedirectToAction(nameof(HospitalLogin));
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Database error during hospital registration for {Email}", model.Email);
                TempData["ErrorMessage"] = "A database error occurred during registration. Please try again.";
                return View(model);
            }
        }

        // ==================== BLOOD BANK LOGIN & REGISTER ====================

        [HttpGet]
        public IActionResult BloodBankLogin()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role == "BloodBank") return RedirectToAction("Dashboard", "BloodBank");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BloodBankLogin(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ModelState.AddModelError("", "Email and password are required.");
                return View();
            }

            try
            {
                var bloodBanks = await _bloodBankRepository.FindAsync(b => b.Email.ToLower() == email.ToLower());
                var bloodBank = bloodBanks.FirstOrDefault();

                if (bloodBank != null && PasswordHasher.Verify(password, bloodBank.Password, out bool needsRehash))
                {
                    if (needsRehash)
                    {
                        bloodBank.Password = PasswordHasher.HashPassword(password);
                        bloodBank.UpdatedAt = DateTime.UtcNow;
                        _bloodBankRepository.Update(bloodBank);
                        await _bloodBankRepository.SaveChangesAsync();
                    }

                    HttpContext.Session.SetString("UserRole", "BloodBank");
                    HttpContext.Session.SetString("BloodBankId", bloodBank.Id.ToString());
                    HttpContext.Session.SetString("UserId", bloodBank.Id.ToString());
                    HttpContext.Session.SetString("BloodBankName", bloodBank.Name);
                    HttpContext.Session.SetString("UserName", bloodBank.Name);
                    HttpContext.Session.SetString("UserEmail", bloodBank.Email);
                    HttpContext.Session.SetString("LastActivityAt", DateTime.UtcNow.ToString("o"));

                    return RedirectToAction("Dashboard", "BloodBank");
                }

                ModelState.AddModelError("", "Invalid credentials for Blood Bank account.");
                return View();
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Database error during blood bank login attempt for {Email}", email);
                TempData["ErrorMessage"] = "A database error occurred during login. Please try again later.";
                return RedirectToAction("Error", "Home");
            }
        }

        [HttpGet]
        public IActionResult BloodBankRegister()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BloodBankRegister(BloodBank model, string confirmPassword)
        {
            if (string.IsNullOrEmpty(model.Password) || model.Password.Length < 8)
            {
                ModelState.AddModelError("Password", "Password must be at least 8 characters long.");
            }

            if (model.Password != confirmPassword)
            {
                ModelState.AddModelError("confirmPassword", "Passwords do not match.");
            }

            try
            {
                var existing = await _bloodBankRepository.FindAsync(b => b.Email.ToLower() == model.Email.ToLower());
                if (existing.Any())
                {
                    ModelState.AddModelError("Email", "A blood bank with this email is already registered.");
                }

                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                model.Password = PasswordHasher.HashPassword(model.Password);
                model.CreatedAt = DateTime.UtcNow;
                model.UpdatedAt = DateTime.UtcNow;

                await _bloodBankRepository.AddAsync(model);
                await _bloodBankRepository.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Blood Bank '{model.Name}' registered successfully! You may now log in.";
                return RedirectToAction(nameof(BloodBankLogin));
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Database error during blood bank registration for {Email}", model.Email);
                TempData["ErrorMessage"] = "A database error occurred during registration. Please try again.";
                return View(model);
            }
        }

        // ==================== COMMON LOGOUT & RESET ====================

        public IActionResult Logout()
        {
            HttpContext.Session.Clear(); // Clear all session data
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            var role = HttpContext.Session.GetString("UserRole");
            if (role == "Admin") return RedirectToAction("Index", "Admin");
            if (role == "User") return RedirectToAction("Dashboard", "Donor");
            if (role == "Hospital") return RedirectToAction("Dashboard", "Hospital");
            if (role == "BloodBank") return RedirectToAction("Dashboard", "BloodBank");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                ModelState.AddModelError("", "Email is required.");
                return View();
            }

            try
            {
                var donor = await _donorRepository.GetDonorByEmailAsync(email);
                if (donor == null)
                {
                    ModelState.AddModelError("", "This email is not registered in our database.");
                    return View();
                }

                var token = Guid.NewGuid().ToString();
                var resetToken = new PasswordResetToken
                {
                    DonorId = donor.Id,
                    Token = token,
                    ExpiresAt = DateTime.Now.AddHours(1),
                    IsUsed = false
                };

                await _tokenRepository.AddAsync(resetToken);
                await _tokenRepository.SaveChangesAsync();

                var resetLink = Url.Action("ResetPassword", "Account", new { token = token }, Request.Scheme);
                TempData["ResetLink"] = resetLink;
                TempData["SuccessMessage"] = "A password reset link has been generated. Please use the simulator box below.";

                return View();
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Database error during forgot password for {Email}", email);
                TempData["ErrorMessage"] = "A database error occurred while processing your request. Please try again later.";
                return RedirectToAction("Error", "Home");
            }
        }

        [HttpGet]
        public async Task<IActionResult> ResetPassword(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                TempData["ErrorMessage"] = "Reset token is missing.";
                return RedirectToAction("UserLogin");
            }

            try
            {
                var tokens = await _tokenRepository.FindAsync(t => t.Token == token);
                var resetToken = tokens.FirstOrDefault();

                if (resetToken == null)
                {
                    TempData["ErrorMessage"] = "Invalid password reset token.";
                    return RedirectToAction("UserLogin");
                }

                if (resetToken.IsUsed)
                {
                    TempData["ErrorMessage"] = "This reset token has already been used.";
                    return RedirectToAction("UserLogin");
                }

                if (resetToken.ExpiresAt < DateTime.Now)
                {
                    TempData["ErrorMessage"] = "This reset token has expired.";
                    return RedirectToAction("UserLogin");
                }

                ViewBag.Token = token;
                return View();
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Database error looking up reset token {Token}", token);
                TempData["ErrorMessage"] = "A database error occurred. Please try again later.";
                return RedirectToAction("Error", "Home");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string token, string password, string confirmPassword)
        {
            if (string.IsNullOrEmpty(token))
            {
                TempData["ErrorMessage"] = "Token is missing.";
                return RedirectToAction("UserLogin");
            }

            ViewBag.Token = token;

            if (string.IsNullOrEmpty(password) || password.Length < 8)
            {
                ModelState.AddModelError("", "Password must be at least 8 characters long.");
                return View();
            }

            var hasUpper = password.Any(char.IsUpper);
            var hasLower = password.Any(char.IsLower);
            var hasDigit = password.Any(char.IsDigit);
            var hasSpecial = password.Any(c => !char.IsLetterOrDigit(c));
            if (!hasUpper || !hasLower || !hasDigit || !hasSpecial)
            {
                ModelState.AddModelError("", "Password must have uppercase, lowercase, number, and special character.");
                return View();
            }

            if (password != confirmPassword)
            {
                ModelState.AddModelError("", "Passwords do not match.");
                return View();
            }

            try
            {
                var tokens = await _tokenRepository.FindAsync(t => t.Token == token);
                var resetToken = tokens.FirstOrDefault();

                if (resetToken == null || resetToken.IsUsed || resetToken.ExpiresAt < DateTime.Now)
                {
                    TempData["ErrorMessage"] = "The reset token is invalid, used, or expired.";
                    return RedirectToAction("UserLogin");
                }

                var donor = await _donorRepository.GetByIdAsync(resetToken.DonorId);
                if (donor == null)
                {
                    TempData["ErrorMessage"] = "Donor account associated with this token could not be found.";
                    return RedirectToAction("UserLogin");
                }

                string hashedPassword = PasswordHasher.HashPassword(password);
                donor.Password = hashedPassword;
                donor.UpdatedAt = DateTime.Now;
                resetToken.IsUsed = true;

                _donorRepository.Update(donor);
                _tokenRepository.Update(resetToken);

                await _donorRepository.SaveChangesAsync();
                await _tokenRepository.SaveChangesAsync();

                TempData["SuccessMessage"] = "Your password has been successfully reset! You can now log in.";
                return RedirectToAction("UserLogin");
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Database error resetting password with token {Token}", token);
                TempData["ErrorMessage"] = "A database error occurred while resetting your password. Please try again later.";
                return RedirectToAction("Error", "Home");
            }
        }
    }
}
