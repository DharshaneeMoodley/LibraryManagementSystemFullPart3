using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using LibraryManagementSystem.Attributes;

namespace LibraryManagementSystem.Controllers
{
    [Authorize] // Require authentication for all actions
    [AuthorizeRoles("Librarian", "Admin", "SuperAdmin")] // Only these roles can access
    public class BooksController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly FileEncryptionService _encryptionService;
        private readonly AuthService _authService;
        private readonly ILogger<BooksController> _logger;

        public BooksController(
            LibraryDbContext context,
            IWebHostEnvironment environment,
            AuthService authService,
            ILogger<BooksController> logger)
        {
            _context = context;
            _environment = environment;
            _encryptionService = new FileEncryptionService();
            _authService = authService;
            _logger = logger;
        }

        // GET: /Books - Show only books submitted by current librarian (or all for admins)
        public async Task<IActionResult> Index()
        {
            try
            {
                var currentUserId = _authService.GetCurrentUserId();
                var currentRole = _authService.GetCurrentUserRoles(); // ← Use this instead

                IQueryable<Book> booksQuery = _context.Books
                    .Include(b => b.Documents)
                    .Include(b => b.Reviews);

                // Librarians see only their own books
                if (currentRole.Contains("Librarian"))
                {
                    booksQuery = booksQuery.Where(b => b.SubmittedByUserId == currentUserId);
                }

                // Execute query FIRST, then loop
                var books = await booksQuery
                    .OrderByDescending(b => b.SubmittedDate)
                    .ToListAsync();

                // NOW fetch user names for each book
                foreach (var book in books)
                {
                    // Get submitter name
                    var submitterInfo = await _authService.GetUserInfoAsync(book.SubmittedByUserId);
                    book.SubmittedBy = submitterInfo?.FullName ?? $"User {book.SubmittedByUserId}";

                    // Get reviewer name if reviewed
                    if (book.ReviewedByUserId > 0)
                    {
                        var reviewerInfo = await _authService.GetUserInfoAsync((int)book.ReviewedByUserId);
                        book.ReviewedBy = reviewerInfo?.FullName ?? $"User {book.ReviewedByUserId}";
                    }
                }

                return View(books);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading books");
                ViewBag.Error = "Unable to load books";
                return View(new List<Book>());
            }
        }

        // GET: /Books/Add
        public IActionResult Add()
        {
            return View();
        }

        // POST: /Books/Add - Add form data to the database
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(List<IFormFile> documents, Book book)
        {
            try
            {
                if (string.IsNullOrEmpty(book.Title))
                {
                    ViewBag.Error = "Book title is required";
                    return View(book);
                }

                if (string.IsNullOrEmpty(book.Author))
                {
                    ViewBag.Error = "Book author is required";
                    return View(book);
                }

                // Set submission details
                var currentUserId = _authService.GetCurrentUserId();

                book.SubmittedByUserId = currentUserId;
                book.SubmittedDate = DateTime.Now;
                book.Status = BookStatus.Pending;

                // ✅ DON'T set ReviewedByUserId - leave it NULL
                book.ReviewedByUserId = null;  // Explicitly set to null
                book.ReviewedDate = null;      // Not reviewed yet

                // Handle file uploads
                if (documents != null && documents.Count > 0)
                {
                    foreach (var file in documents)
                    {
                        if (file.Length > 0)
                        {
                            var allowedExtensions = new[] { ".pdf", ".docx", ".txt", ".xlsx" };
                            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

                            if (!allowedExtensions.Contains(extension))
                            {
                                ViewBag.Error = $"File extension {extension} not allowed";
                                return View(book);
                            }

                            var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");
                            Directory.CreateDirectory(uploadsFolder);

                            var uniqueFileName = Guid.NewGuid().ToString() + ".encrypted";
                            var encryptedFilePath = Path.Combine(uploadsFolder, uniqueFileName);

                            using (var fileStream = file.OpenReadStream())
                            {
                                await _encryptionService.EncryptFileAsync(fileStream, encryptedFilePath);
                            }

                            book.Documents.Add(new UploadedDocument
                            {
                                FileName = file.FileName,
                                FilePath = "/uploads/" + uniqueFileName,
                                FileSize = file.Length,
                                IsEncrypted = true,
                                UploadedDate = DateTime.Now
                            });
                        }
                    }
                }

                // Add to database
                _context.Books.Add(book);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Book '{Title}' submitted by user {UserId}", book.Title, currentUserId);

                TempData["Success"] = "Book submitted successfully";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting book");
                ViewBag.Error = "Error submitting book: " + ex.Message;
                return View(book);
            }
        }

        // GET: /Books/Details/5
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var currentUserId = _authService.GetCurrentUserId();
                var roles = _authService.GetCurrentUserRoles();

                var book = await _context.Books
                    .Include(b => b.Documents)
                    .Include(b => b.Reviews)
                    .FirstOrDefaultAsync(b => b.Id == id);

                if (book == null)
                {
                    TempData["Error"] = "Book not found.";
                    return RedirectToAction(nameof(Index));
                }

                // Librarians can only see their own books
                if (roles.Contains("Librarian") && !roles.Contains("Admin") && !roles.Contains("SuperAdmin"))
                {
                    if (book.SubmittedByUserId != currentUserId)
                    {
                        TempData["Error"] = "You don't have permission to view this book.";
                        return RedirectToAction(nameof(Index));
                    }
                }

                book.SubmittedBy = _authService.GetCurrentUserFullName() ?? "Unknown";

                return View(book);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading book {id}");
                TempData["Error"] = "Error loading book";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: /Books/DownloadDocument
        public async Task<IActionResult> DownloadDocument(int bookId, int docId)
        {
            try
            {
                var currentUserId = _authService.GetCurrentUserId();
                var roles = _authService.GetCurrentUserRoles();

                var book = await _context.Books
                    .Include(b => b.Documents)
                    .FirstOrDefaultAsync(b => b.Id == bookId);

                if (book == null)
                {
                    return NotFound("Book not found.");
                }

                // Librarians can only download documents from their own books
                if (roles.Contains("Librarian") && !roles.Contains("Admin") && !roles.Contains("SuperAdmin"))
                {
                    if (book.SubmittedByUserId != currentUserId)
                    {
                        return Forbid();
                    }
                }

                var document = book.Documents.FirstOrDefault(doc => doc.Id == docId);
                if (document == null)
                {
                    return NotFound("Document not found.");
                }

                var encryptedFilePath = Path.Combine(_environment.WebRootPath, document.FilePath.TrimStart('/'));

                if (!System.IO.File.Exists(encryptedFilePath))
                {
                    return NotFound("File not found.");
                }

                var decryptedStream = await _encryptionService.DecryptFileAsync(encryptedFilePath);

                var contentType = Path.GetExtension(document.FileName).ToLower() switch
                {
                    ".pdf" => "application/pdf",
                    ".txt" => "text/plain",
                    ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                    ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    _ => "application/octet-stream"
                };

                return File(decryptedStream, contentType, document.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error downloading document {docId}");
                return BadRequest("Error downloading file: " + ex.Message);
            }
        }
    }
}