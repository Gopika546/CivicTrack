
using CivicTrack.Data;
using CivicTrack.DTOs.Complaints;
using CivicTrack.Models;
using CivicTrack.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CivicTrack.Controllers.API
{
    [ApiController]
    [Route("api/worker/tasks")]
    [Authorize(Roles = "Worker")]
    public class WorkerTasksController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _environment;
        private readonly UserManager<ApplicationUser> _userManager;

        private const long MaxImageSize = 5 * 1024 * 1024;

        private static readonly string[] AllowedExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        public WorkerTasksController(
            ApplicationDbContext db,
            IWebHostEnvironment environment,
            UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _environment = environment;
            _userManager = userManager;
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new UnauthorizedAccessException();
        }

        // GET: api/worker/tasks
        [HttpGet]
        public async Task<IActionResult> GetMyTasks()
        {
            var workerId = GetUserId();

            var tasks = await _db.Complaints
                .AsNoTracking()
                .Where(c => c.AssignedWorkerId == workerId)
                .Include(c => c.Category)
                .Include(c => c.Citizen)
                .Include(c => c.Images)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new
                {
                    c.ComplaintId,
                    c.ComplaintNumber,
                    c.Title,
                    c.Description,
                    Category = c.Category.CategoryName,
                    Citizen = c.Citizen.FullName,
                    c.Address,
                    Priority = c.Priority.ToString(),
                    Status = c.Status.ToString(),
                    c.CreatedAt,
                    Images = c.Images.Select(i => i.ImagePath)
                })
                .ToListAsync();

            return Ok(tasks);
        }

        // GET: api/worker/tasks/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetTaskById(int id)
        {
            var workerId = GetUserId();

            var complaint = await _db.Complaints
                .AsNoTracking()
                .Include(c => c.Category)
                .Include(c => c.Citizen)
                .Include(c => c.Images)
                .Include(c => c.StatusHistory)
                    .ThenInclude(h => h.ChangedBy)
                .FirstOrDefaultAsync(c =>
                    c.ComplaintId == id &&
                    c.AssignedWorkerId == workerId);

            if (complaint == null)
            {
                return NotFound(new
                {
                    message = "Assigned task not found."
                });
            }

            return Ok(new
            {
                complaint.ComplaintId,
                complaint.ComplaintNumber,
                complaint.Title,
                complaint.Description,
                Category = complaint.Category.CategoryName,
                Citizen = complaint.Citizen.FullName,
                complaint.Address,
                Priority = complaint.Priority.ToString(),
                Status = complaint.Status.ToString(),
                complaint.CreatedAt,
                Images = complaint.Images.Select(i => i.ImagePath),
                History = complaint.StatusHistory
                    .OrderBy(h => h.ChangedAt)
                    .Select(h => new
                    {
                        OldStatus = h.OldStatus.ToString(),
                        NewStatus = h.NewStatus.ToString(),
                        ChangedBy = h.ChangedBy.FullName,
                        h.Remarks,
                        h.ChangedAt
                    })
            });
        }

        // PUT: api/worker/tasks/5/status
        [HttpPut("{id:int}/status")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UpdateTaskStatus(
            int id,
            [FromForm] UpdateComplaintStatusRequest request)
        {
            var workerId = GetUserId();

            var complaint = await _db.Complaints
                .FirstOrDefaultAsync(c =>
                    c.ComplaintId == id &&
                    c.AssignedWorkerId == workerId);

            if (complaint == null)
            {
                return NotFound(new
                {
                    message = "Assigned task not found."
                });
            }

            if (!Enum.TryParse<ComplaintStatus>(
                request.Status,
                true,
                out var newStatus))
            {
                return BadRequest(new
                {
                    message = "Invalid complaint status."
                });
            }

            // Worker can only start work or submit it for verification.
            if (newStatus != ComplaintStatus.InProgress &&
                newStatus != ComplaintStatus.PendingVerification)
            {
                return BadRequest(new
                {
                    message = "Worker can only set InProgress or PendingVerification."
                });
            }

            if (newStatus == ComplaintStatus.InProgress &&
                complaint.Status != ComplaintStatus.Assigned &&
                complaint.Status != ComplaintStatus.Reopened)
            {
                return BadRequest(new
                {
                    message = "Only assigned or reopened tasks can be started."
                });
            }

            if (newStatus == ComplaintStatus.PendingVerification &&
                complaint.Status != ComplaintStatus.InProgress)
            {
                return BadRequest(new
                {
                    message = "Start the task before submitting it for verification."
                });
            }

            if (newStatus == ComplaintStatus.PendingVerification)
            {
                if (request.ResolutionImages == null ||
                    request.ResolutionImages.Count == 0)
                {
                    return BadRequest(new
                    {
                        message = "Upload at least one resolution proof image."
                    });
                }
            }

            if (request.ResolutionImages != null)
            {
                if (request.ResolutionImages.Count > 5)
                {
                    return BadRequest(new
                    {
                        message = "Maximum 5 images are allowed."
                    });
                }

                if (request.ResolutionImages.Any(i =>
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

            var oldStatus = complaint.Status;

            complaint.Status = newStatus;
            complaint.UpdatedAt = DateTime.UtcNow;

            _db.ComplaintStatusHistories.Add(
                new ComplaintStatusHistory
                {
                    ComplaintId = complaint.ComplaintId,
                    OldStatus = oldStatus,
                    NewStatus = newStatus,
                    ChangedById = workerId,
                    Remarks = request.Remarks
                }
            );

            if (request.ResolutionImages != null)
            {
                foreach (var image in request.ResolutionImages)
                {
                    var imagePath = await SaveImageAsync(image);

                    _db.ComplaintImages.Add(new ComplaintImage
                    {
                        ComplaintId = complaint.ComplaintId,
                        ImagePath = imagePath,
                        ImageType = ComplaintImageType.Resolution
                    });
                }
            }

            // Notify the citizen about every worker status update.
            _db.Notifications.Add(new Notification
            {
                UserId = complaint.CitizenId,
                ComplaintId = complaint.ComplaintId,
                Message = newStatus == ComplaintStatus.InProgress
                    ? $"Work started for complaint {complaint.ComplaintNumber}."
                    : $"Work completed and submitted for verification: {complaint.ComplaintNumber}."
            });

            // When the worker submits proof, notify every active Admin.
            if (newStatus == ComplaintStatus.PendingVerification)
            {
                var admins = await _userManager.GetUsersInRoleAsync("Admin");

                foreach (var admin in admins.Where(a => a.IsActive))
                {
                    _db.Notifications.Add(new Notification
                    {
                        UserId = admin.Id,
                        ComplaintId = complaint.ComplaintId,
                        Message = $"Worker {User.Identity?.Name ?? "A worker"} submitted resolution proof for complaint {complaint.ComplaintNumber}. Please verify the photos."
                    });
                }
            }

            await _db.SaveChangesAsync();

            return Ok(new
            {
                message = "Task status updated successfully.",
                complaint.ComplaintNumber,
                oldStatus = oldStatus.ToString(),
                newStatus = newStatus.ToString()
            });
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
