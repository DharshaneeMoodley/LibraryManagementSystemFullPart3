using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using LibraryManagementSystem.Attributes;

namespace LibraryManagementSystem.Controllers
{
    [Authorize]
    [AuthorizeRoles("Admin", "SuperAdmin")]
    public class AdminController : Controller
    {
        private readonly LibraryDbContext _context;
        private readonly AuthService _authService;
        private readonly ILogger<AdminController> _logger;

        public AdminController(LibraryDbContext context, AuthService authService, ILogger<AdminController> logger)
        {
            _context = context;
            _authService = authService;
            _logger = logger;
        }

        public async Task<IActionResult> Index(string? filter)
        {
            try
            {
                var query = _context.Books.Include(b => b.Documents).Include(b => b.Reviews).AsQueryable();

                if (!string.IsNullOrEmpty(filter))
                {
                    switch (filter.ToLower())
                    {
                        case "pending": query = query.Where(b => b.Status == BookStatus.Pending); break;
                        case "approved": query = query.Where(b => b.Status == BookStatus.Approved); break;
                        case "declined": query = query.Where(b => b.Status == BookStatus.Declined); break;
                    }
                }

                var books = await query.OrderByDescending(b => b.SubmittedDate).ToListAsync();

                foreach (var book in books)
                {
                    var userInfo = await _authService.GetUserInfoAsync(book.SubmittedByUserId);
                    book.SubmittedBy = userInfo?.FullName ?? $"User {book.SubmittedByUserId}";
                }

                ViewBag.Filter = filter ?? "all";
                ViewBag.PendingCount = await _context.Books.CountAsync(b => b.Status == BookStatus.Pending);
                ViewBag.ApprovedCount = await _context.Books.CountAsync(b => b.Status == BookStatus.Approved);
                ViewBag.DeclinedCount = await _context.Books.CountAsync(b => b.Status == BookStatus.Declined);

                return View(books);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading admin dashboard");
                ViewBag.Error = "Unable to load books";
                return View(new List<Book>());
            }
        }

        public async Task<IActionResult> Review(int id)
        {
            try
            {
                var book = await _context.Books.Include(b => b.Documents).Include(b => b.Reviews).FirstOrDefaultAsync(b => b.Id == id);
                if (book == null)
                {
                    TempData["Error"] = "Book not found";
                    return RedirectToAction(nameof(Index));
                }

                var submitterInfo = await _authService.GetUserInfoAsync(book.SubmittedByUserId);
                book.SubmittedBy = submitterInfo?.FullName ?? $"User {book.SubmittedByUserId}";

                foreach (var review in book.Reviews)
                {
                    var reviewerInfo = await _authService.GetUserInfoAsync(review.ReviewerId);
                    review.ReviewerName = reviewerInfo?.FullName ?? $"User {review.ReviewerId}";
                    review.ReviewerRole = reviewerInfo?.Role ?? "Unknown";
                }

                return View(book);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading book {BookId}", id);
                TempData["Error"] = "Unable to load book";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, string? comments)
        {
            try
            {
                var book = await _context.Books.Include(b => b.Reviews).FirstOrDefaultAsync(b => b.Id == id);
                if (book == null)
                {
                    TempData["Error"] = "Book not found";
                    return RedirectToAction(nameof(Index));
                }

                var currentUserId = _authService.GetCurrentUserId();

                book.Status = BookStatus.Approved;
                book.ReviewedByUserId = currentUserId;
                book.ReviewedDate = DateTime.Now;

                book.Reviews.Add(new BookReview
                {
                    BookId = book.Id,
                    ReviewerId = currentUserId,
                    ReviewDate = DateTime.Now,
                    Decision = BookStatus.Approved,
                    Comments = string.IsNullOrWhiteSpace(comments) ? "Approved for library collection" : comments
                });

                await _context.SaveChangesAsync();
                TempData["Success"] = $"Book '{book.Title}' approved!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving book {BookId}", id);
                TempData["Error"] = "Error approving book";
                return RedirectToAction(nameof(Review), new { id });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decline(int id, string? comments)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(comments))
                {
                    TempData["Error"] = "Please provide a reason for declining";
                    return RedirectToAction(nameof(Review), new { id });
                }

                var book = await _context.Books.Include(b => b.Reviews).FirstOrDefaultAsync(b => b.Id == id);
                if (book == null)
                {
                    TempData["Error"] = "Book not found";
                    return RedirectToAction(nameof(Index));
                }

                var currentUserId = _authService.GetCurrentUserId();

                book.Status = BookStatus.Declined;
                book.ReviewedByUserId = currentUserId;
                book.ReviewedDate = DateTime.Now;

                book.Reviews.Add(new BookReview
                {
                    BookId = book.Id,
                    ReviewerId = currentUserId,
                    ReviewDate = DateTime.Now,
                    Decision = BookStatus.Declined,
                    Comments = comments
                });

                await _context.SaveChangesAsync();
                TempData["Success"] = $"Book '{book.Title}' declined";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error declining book {BookId}", id);
                TempData["Error"] = "Error declining book";
                return RedirectToAction(nameof(Review), new { id });
            }
        }
    }
}