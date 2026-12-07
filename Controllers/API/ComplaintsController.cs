
using CivicTrack.Data;
using CivicTrack.DTOs.Complaints;
using CivicTrack.Models;
using CivicTrack.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CivicTrack.Controllers.API
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Citizen")]
    public class ComplaintsController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        private const long MaxImageSize = 5 * 1024 * 1024;

        private static readonly string[] AllowedExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        public ComplaintsController(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _db = db;
            _userManager = userManager;
            _environment = environment;
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new UnauthorizedAccessException();
        }

        // GET: api/complaints/categories
        [HttpGet("categories")]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await _db.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.CategoryName)
                .Select(c => new
                {
                    c.CategoryId,
                    c.CategoryName,
                    c.Description
                })
                .ToListAsync();

            return Ok(categories);
        }

        // POST: api/complaints
        [HttpPost]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> CreateComplaint(
            [FromForm] CreateComplaintRequest request)
        {
            var category = await _db.Categories
                .FirstOrDefaultAsync(c =>
                    c.CategoryId == request.CategoryId &&
                    c.IsActive);

            if (category == null)
            {
                return BadRequest(new
                {
                    message = "Invalid complaint category."
                });
            }

            if (request.Latitude is < -90 or > 90 ||
                request.Longitude is < -180 or > 180)
            {
                return BadRequest(new
                {
                    message = "Invalid location coordinates."
                });
            }

            if (request.Images != null)
            {
                if (request.Images.Count > 5)
                {
                    return BadRequest(new
                    {
                        message = "Maximum 5 images are allowed."
                    });
                }

                if (request.Images.Any(i =>
                    i.Length == 0 ||
                    i.Length > MaxImageSize ||
                    !AllowedExtensions.Contains(
                        Path.GetExtension(i.FileName).ToLowerInvariant()
                    ) ||
                    !new[] { "image/jpeg", "image/png", "image/webp" }
                        .Contains(i.ContentType.ToLowerInvariant())))
                {
                    return BadRequest(new
                    {
                        message = "Each image must be JPG, PNG or WEBP and below 5 MB."
                    });
                }
            }

            var userId = GetUserId();

            var complaint = new Complaint
            {
                ComplaintNumber =
                    $"CT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",

                Title = request.Title.Trim(),
                Description = request.Description.Trim(),
                CategoryId = request.CategoryId,
                CitizenId = userId,
                Address = request.Address.Trim(),
                Latitude = request.Latitude,
                Longitude = request.Longitude,
                Status = ComplaintStatus.Submitted,
                Priority = ComplaintPriority.Medium,
                CreatedAt = DateTime.UtcNow
            };

            await _db.Complaints.AddAsync(complaint);
            await _db.SaveChangesAsync();

            // Save initial status history
            var history = new ComplaintStatusHistory
            {
                ComplaintId = complaint.ComplaintId,
                OldStatus = null,
                NewStatus = ComplaintStatus.Submitted,
                ChangedById = userId,
                Remarks = "Complaint submitted by citizen."
            };

            await _db.ComplaintStatusHistories.AddAsync(history);

            // Save complaint images
            if (request.Images != null)
            {
                foreach (var image in request.Images)
                {
                    var imagePath = await SaveImageAsync(image);

                    var complaintImage = new ComplaintImage
                    {
                        ComplaintId = complaint.ComplaintId,
                        ImagePath = imagePath,
                        ImageType = ComplaintImageType.Issue
                    };

                    await _db.ComplaintImages.AddAsync(complaintImage);
                }
            }

            // Notify all Admin users about the new complaint
            var admins = await _userManager.GetUsersInRoleAsync("Admin");

            foreach (var admin in admins)
            {
                _db.Notifications.Add(new Notification
                {
                    UserId = admin.Id,
                    ComplaintId = complaint.ComplaintId,
                    Message = $"New complaint submitted: {complaint.ComplaintNumber}",
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();

            return Ok(new
            {
                message = "Complaint submitted successfully.",
                complaint.ComplaintId,
                complaint.ComplaintNumber,
                status = complaint.Status.ToString()
            });
        }

        // GET: api/complaints/my
        [HttpGet("my")]
        public async Task<IActionResult> GetMyComplaints()
        {
            var userId = GetUserId();

            var complaints = await _db.Complaints
                .AsNoTracking()
                .Where(c => c.CitizenId == userId)
                .Include(c => c.Category)
                .Include(c => c.Citizen)
                .Include(c => c.AssignedWorker)
                .Include(c => c.Images)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            var result = complaints.Select(c => new ComplaintResponse
            {
                ComplaintId = c.ComplaintId,
                ComplaintNumber = c.ComplaintNumber,
                Title = c.Title,
                Description = c.Description,
                CategoryName = c.Category.CategoryName,
                CitizenName = c.Citizen.FullName,
                AssignedWorkerName = c.AssignedWorker?.FullName,
                Status = c.Status,
                Priority = c.Priority,
                Address = c.Address,
                Latitude = c.Latitude,
                Longitude = c.Longitude,
                CreatedAt = c.CreatedAt,
                Images = c.Images.Select(i => i.ImagePath).ToList()
            });

            return Ok(result);
        }

        // GET: api/complaints/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetMyComplaintById(int id)
        {
            var userId = GetUserId();

            var complaint = await _db.Complaints
                .AsNoTracking()
                .Include(c => c.Category)
                .Include(c => c.Citizen)
                .Include(c => c.AssignedWorker)
                .Include(c => c.Images)
                .Include(c => c.StatusHistory)
                    .ThenInclude(h => h.ChangedBy)
                .FirstOrDefaultAsync(c =>
                    c.ComplaintId == id &&
                    c.CitizenId == userId);

            if (complaint == null)
            {
                return NotFound(new
                {
                    message = "Complaint not found."
                });
            }

            var response = new ComplaintResponse
            {
                ComplaintId = complaint.ComplaintId,
                ComplaintNumber = complaint.ComplaintNumber,
                Title = complaint.Title,
                Description = complaint.Description,
                CategoryName = complaint.Category.CategoryName,
                CitizenName = complaint.Citizen.FullName,
                AssignedWorkerName = complaint.AssignedWorker?.FullName,
                Status = complaint.Status,
                Priority = complaint.Priority,
                Address = complaint.Address,
                Latitude = complaint.Latitude,
                Longitude = complaint.Longitude,
                CreatedAt = complaint.CreatedAt,
                Images = complaint.Images.Select(i => i.ImagePath).ToList(),

                StatusHistory = complaint.StatusHistory
                    .OrderBy(h => h.ChangedAt)
                    .Select(h => new ComplaintHistoryResponse
                    {
                        OldStatus = h.OldStatus?.ToString(),
                        NewStatus = h.NewStatus.ToString(),
                        ChangedBy = h.ChangedBy.FullName,
                        Remarks = h.Remarks,
                        ChangedAt = h.ChangedAt
                    })
                    .ToList()
            };

            return Ok(response);
        }

        private async Task<string> SaveImageAsync(IFormFile image)
        {
            var uploadFolder = Path.Combine(
                _environment.WebRootPath ?? Path.Combine(
                    _environment.ContentRootPath, "wwwroot"),
                "uploads",
                "complaints"
            );

            Directory.CreateDirectory(uploadFolder);

            var extension = Path.GetExtension(image.FileName)
                .ToLowerInvariant();

            var fileName = $"{Guid.NewGuid():N}{extension}";

            var fullPath = Path.Combine(uploadFolder, fileName);

            await using var stream = new FileStream(
                fullPath,
                FileMode.Create
            );

            await image.CopyToAsync(stream);

            return $"/uploads/complaints/{fileName}";
        }
    }
}
