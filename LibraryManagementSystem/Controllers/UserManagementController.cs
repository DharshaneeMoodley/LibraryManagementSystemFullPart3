using Microsoft.AspNetCore.Mvc;
using LibraryManagementSystem.Services;
using LibraryManagementSystem.Attributes;

namespace LibraryManagementSystem.Controllers
{
    [Authorize]
    [AuthorizeRoles("SuperAdmin")] // Only SuperAdmin can access
    public class UserManagementController : Controller
    {
        private readonly AuthService _authService;
        private readonly ILogger<UserManagementController> _logger;

        public UserManagementController(AuthService authService, ILogger<UserManagementController> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        // GET: /UserManagement
        public async Task<IActionResult> Index()
        {
            try
            {
                var users = await _authService.GetAllUsersAsync();
                return View(users ?? new List<UserDto>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading users");
                ViewBag.Error = "Unable to load users";
                return View(new List<UserDto>());
            }
        }

        // GET: /UserManagement/Create
        public async Task<IActionResult> Create()
        {
            try
            {
                var roles = await _authService.GetAllRolesAsync();
                ViewBag.Roles = roles ?? new List<RoleDto>();
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading roles");
                ViewBag.Error = "Unable to load roles";
                return View();
            }
        }

        // POST: /UserManagement/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.UserName) ||
                    string.IsNullOrWhiteSpace(request.Email) ||
                    string.IsNullOrWhiteSpace(request.Password) ||
                    string.IsNullOrWhiteSpace(request.FullName))
                {
                    ViewBag.Error = "All fields are required";
                    var roles = await _authService.GetAllRolesAsync();
                    ViewBag.Roles = roles ?? new List<RoleDto>();
                    return View(request);
                }

                if (request.RoleIds == null || !request.RoleIds.Any())
                {
                    ViewBag.Error = "Please select at least one role";
                    var roles = await _authService.GetAllRolesAsync();
                    ViewBag.Roles = roles ?? new List<RoleDto>();
                    return View(request);
                }

                var result = await _authService.CreateUserAsync(request);

                if (result?.Success == true)
                {
                    _logger.LogInformation($"User {request.UserName} created successfully");
                    TempData["Success"] = "User created successfully";
                    return RedirectToAction(nameof(Index));
                }

                ViewBag.Error = result?.Message ?? "Error creating user";
                var rolesForView = await _authService.GetAllRolesAsync();
                ViewBag.Roles = rolesForView ?? new List<RoleDto>();
                return View(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user");
                ViewBag.Error = "Error creating user";
                var roles = await _authService.GetAllRolesAsync();
                ViewBag.Roles = roles ?? new List<RoleDto>();
                return View(request);
            }
        }

        // GET: /UserManagement/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var user = await _authService.GetUserByIdAsync(id);
                if (user == null)
                {
                    TempData["Error"] = "User not found";
                    return RedirectToAction(nameof(Index));
                }

                var roles = await _authService.GetAllRolesAsync();
                ViewBag.Roles = roles ?? new List<RoleDto>();
                ViewBag.AllRoles = roles ?? new List<RoleDto>();

                return View(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading user {id}");
                TempData["Error"] = "Error loading user";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: /UserManagement/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UpdateUserRequest request)
        {
            try
            {
                if (id != request.UserId)
                {
                    TempData["Error"] = "User ID mismatch";
                    return RedirectToAction(nameof(Index));
                }

                if (string.IsNullOrWhiteSpace(request.UserName) ||
                    string.IsNullOrWhiteSpace(request.Email) ||
                    string.IsNullOrWhiteSpace(request.FullName))
                {
                    ViewBag.Error = "All fields are required";
                    var user = await _authService.GetUserByIdAsync(id);
                    var roles = await _authService.GetAllRolesAsync();
                    ViewBag.Roles = roles ?? new List<RoleDto>();
                    return View(user);
                }

                var result = await _authService.UpdateUserAsync(request);

                if (result?.Success == true)
                {
                    _logger.LogInformation($"User {request.UserId} updated successfully");
                    TempData["Success"] = "User updated successfully";
                    return RedirectToAction(nameof(Index));
                }

                ViewBag.Error = result?.Message ?? "Error updating user";
                var userForView = await _authService.GetUserByIdAsync(id);
                var rolesForView = await _authService.GetAllRolesAsync();
                ViewBag.Roles = rolesForView ?? new List<RoleDto>();
                return View(userForView);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating user {id}");
                ViewBag.Error = "Error updating user";
                var user = await _authService.GetUserByIdAsync(id);
                var roles = await _authService.GetAllRolesAsync();
                ViewBag.Roles = roles ?? new List<RoleDto>();
                return View(user);
            }
        }

        // GET: /UserManagement/Details/5
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var user = await _authService.GetUserByIdAsync(id);
                if (user == null)
                {
                    TempData["Error"] = "User not found";
                    return RedirectToAction(nameof(Index));
                }

                return View(user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading user {id}");
                TempData["Error"] = "Error loading user";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}