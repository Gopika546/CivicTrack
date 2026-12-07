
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
    [Route("api/admin/complaints")]
    [Authorize(Roles = "Admin")]
    public class AdminComplaintsController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminComplaintsController(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new UnauthorizedAccessException();
        }

        // GET: api/admin/complaints/pending
        [HttpGet("pending")]
        public async Task<IActionResult> GetPendingComplaints()
        {
            var complaints = await _db.Complaints
                .AsNoTracking()
                .Where(c => c.Status == ComplaintStatus.Submitted)
                .Include(c => c.Category)
                .Include(c => c.Citizen)
                .Include(c => c.Images)
                .OrderBy(c => c.CreatedAt)
                .Select(c => new
                {
                    c.ComplaintId,
                    c.ComplaintNumber,
                    c.Title,
                    c.Description,
                    Category = c.Category.CategoryName,
                    Citizen = c.Citizen.FullName,
                    c.Address,
                    c.CreatedAt,
                    Status = c.Status.ToString(),
                    Priority = c.Priority.ToString(),
                    Images = c.Images.Select(i => i.ImagePath)
                })
                .ToListAsync();

            return Ok(complaints);
        }

        // GET: api/admin/complaints
        [HttpGet]
        public async Task<IActionResult> GetAllComplaints()
        {
            var complaints = await _db.Complaints
                .AsNoTracking()
                .Include(c => c.Category)
                .Include(c => c.Citizen)
                .Include(c => c.AssignedWorker)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new
                {
                    c.ComplaintId,
                    c.ComplaintNumber,
                    c.Title,
                    Category = c.Category.CategoryName,
                    Citizen = c.Citizen.FullName,
                    AssignedWorker = c.AssignedWorker != null
                        ? c.AssignedWorker.FullName : null,
                    Status = c.Status.ToString(),
                    Priority = c.Priority.ToString(),
                    c.CreatedAt
                })
                .ToListAsync();

            return Ok(complaints);
        }

        // GET: api/admin/complaints/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetComplaintDetails(int id)
        {
            var complaint = await _db.Complaints
                .AsNoTracking()
                .Include(c => c.Category)
                .Include(c => c.Citizen)
                .Include(c => c.AssignedWorker)
                .Include(c => c.Images)
                .Include(c => c.StatusHistory)
                    .ThenInclude(h => h.ChangedBy)
                .FirstOrDefaultAsync(c => c.ComplaintId == id);

            if (complaint == null)
            {
                return NotFound(new { message = "Complaint not found." });
            }

            return Ok(new
            {
                complaint.ComplaintId,
                complaint.ComplaintNumber,
                complaint.Title,
                complaint.Description,
                Category = complaint.Category.CategoryName,
                Citizen = complaint.Citizen.FullName,
                AssignedWorker = complaint.AssignedWorker?.FullName,
                complaint.Address,
                Status = complaint.Status.ToString(),
                Priority = complaint.Priority.ToString(),
                complaint.CreatedAt,
                Images = complaint.Images
                    .Where(i => i.ImageType == ComplaintImageType.Issue)
                    .Select(i => i.ImagePath),
                ResolutionImages = complaint.Images
                    .Where(i => i.ImageType == ComplaintImageType.Resolution)
                    .Select(i => i.ImagePath),
                History = complaint.StatusHistory
                    .OrderBy(h => h.ChangedAt)
                    .Select(h => new
                    {
                        OldStatus = h.OldStatus?.ToString(),
                        NewStatus = h.NewStatus.ToString(),
                        ChangedBy = h.ChangedBy.FullName,
                        h.Remarks,
                        h.ChangedAt
                    })
            });
        }

        // POST: api/admin/complaints/5/review
        [HttpPost("{id:int}/review")]
        public async Task<IActionResult> ReviewComplaint(
            int id,
            ReviewComplaintRequest request)
        {
            var complaint = await _db.Complaints
                .FirstOrDefaultAsync(c => c.ComplaintId == id);

            if (complaint == null)
            {
                return NotFound(new
                {
                    message = "Complaint not found."
                });
            }

            if (complaint.Status != ComplaintStatus.Submitted)
            {
                return BadRequest(new
                {
                    message = "Only submitted complaints can be reviewed."
                });
            }

            var oldStatus = complaint.Status;

            if (request.Approved)
            {
                complaint.Status = ComplaintStatus.UnderReview;

                if (!string.IsNullOrWhiteSpace(request.Priority))
                {
                    if (!Enum.TryParse<ComplaintPriority>(
                        request.Priority,
                        true,
                        out var priority))
                    {
                        return BadRequest(new
                        {
                            message = "Invalid priority value."
                        });
                    }

                    complaint.Priority = priority;
                }
            }
            else
            {
                complaint.Status = ComplaintStatus.Rejected;
            }

            complaint.UpdatedAt = DateTime.UtcNow;

            var adminId = GetUserId();

            _db.ComplaintStatusHistories.Add(
                new ComplaintStatusHistory
                {
                    ComplaintId = complaint.ComplaintId,
                    OldStatus = oldStatus,
                    NewStatus = complaint.Status,
                    ChangedById = adminId,
                    Remarks = request.Remarks
                        ?? (request.Approved
                            ? "Complaint approved by admin."
                            : "Complaint rejected by admin.")
                }
            );

            _db.Notifications.Add(new Notification
            {
                UserId = complaint.CitizenId,
                ComplaintId = complaint.ComplaintId,
                Message = request.Approved
                    ? $"Your complaint {complaint.ComplaintNumber} has been approved for review."
                    : $"Your complaint {complaint.ComplaintNumber} has been rejected.",
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();

            return Ok(new
            {
                message = request.Approved
                    ? "Complaint approved."
                    : "Complaint rejected.",
                complaint.ComplaintNumber,
                status = complaint.Status.ToString()
            });
        }

        // GET: api/admin/complaints/workers
        [HttpGet("workers")]
        public async Task<IActionResult> GetWorkers()
        {
            var workers = await _userManager.GetUsersInRoleAsync("Worker");

            var result = workers
                .Where(w => w.IsActive)
                .Select(w => new
                {
                    w.Id,
                    w.FullName,
                    w.Email,
                    w.PhoneNumber
                })
                .ToList();

            return Ok(result);
        }

        // POST: api/admin/complaints/5/assign
        [HttpPost("{id:int}/assign")]
        public async Task<IActionResult> AssignWorker(
            int id,
            AssignComplaintRequest request)
        {
            var complaint = await _db.Complaints
                .FirstOrDefaultAsync(c => c.ComplaintId == id);

            if (complaint == null)
            {
                return NotFound(new
                {
                    message = "Complaint not found."
                });
            }

            if (complaint.Status != ComplaintStatus.UnderReview &&
                complaint.Status != ComplaintStatus.Reopened)
            {
                return BadRequest(new
                {
                    message = "Only approved or reopened complaints can be assigned."
                });
            }

            var worker = await _userManager.FindByIdAsync(request.WorkerId);

            if (worker == null || !worker.IsActive)
            {
                return BadRequest(new
                {
                    message = "Worker not found or inactive."
                });
            }

            var workerRoles = await _userManager.GetRolesAsync(worker);

            if (!workerRoles.Contains("Worker"))
            {
                return BadRequest(new
                {
                    message = "Selected user is not a Worker."
                });
            }

            var oldStatus = complaint.Status;
            var adminId = GetUserId();

            complaint.AssignedWorkerId = worker.Id;
            complaint.Status = ComplaintStatus.Assigned;
            complaint.UpdatedAt = DateTime.UtcNow;

            _db.ComplaintAssignments.Add(new ComplaintAssignment
            {
                ComplaintId = complaint.ComplaintId,
                WorkerId = worker.Id,
                AssignedById = adminId,
                Notes = request.Notes
            });

            _db.ComplaintStatusHistories.Add(
                new ComplaintStatusHistory
                {
                    ComplaintId = complaint.ComplaintId,
                    OldStatus = oldStatus,
                    NewStatus = ComplaintStatus.Assigned,
                    ChangedById = adminId,
                    Remarks = $"Assigned to worker {worker.FullName}."
                }
            );

            _db.Notifications.Add(new Notification
            {
                UserId = worker.Id,
                ComplaintId = complaint.ComplaintId,
                Message = $"New complaint assigned: {complaint.ComplaintNumber}"
            });

            _db.Notifications.Add(new Notification
            {
                UserId = complaint.CitizenId,
                ComplaintId = complaint.ComplaintId,
                Message = $"A worker has been assigned to your complaint {complaint.ComplaintNumber}."
            });

            await _db.SaveChangesAsync();

            return Ok(new
            {
                message = "Worker assigned successfully.",
                complaint.ComplaintNumber,
                worker = worker.FullName,
                status = complaint.Status.ToString()
            });
        }

        // POST: api/admin/complaints/5/verify-resolution
        [HttpPost("{id:int}/verify-resolution")]
        public async Task<IActionResult> VerifyResolution(
            int id,
            ReviewComplaintRequest request)
        {
            var complaint = await _db.Complaints
                .FirstOrDefaultAsync(c => c.ComplaintId == id);

            if (complaint == null)
            {
                return NotFound(new
                {
                    message = "Complaint not found."
                });
            }

            if (complaint.Status != ComplaintStatus.PendingVerification)
            {
                return BadRequest(new
                {
                    message = "This complaint is not awaiting verification."
                });
            }

            var oldStatus = complaint.Status;

            complaint.Status = request.Approved
                ? ComplaintStatus.Resolved
                : ComplaintStatus.Reopened;

            complaint.UpdatedAt = DateTime.UtcNow;

            var adminId = GetUserId();

            _db.ComplaintStatusHistories.Add(
                new ComplaintStatusHistory
                {
                    ComplaintId = complaint.ComplaintId,
                    OldStatus = oldStatus,
                    NewStatus = complaint.Status,
                    ChangedById = adminId,
                    Remarks = request.Remarks
                        ?? (request.Approved
                            ? "Resolution verified by admin."
                            : "Resolution rejected. Complaint reopened.")
                }
            );

            _db.Notifications.Add(new Notification
            {
                UserId = complaint.CitizenId,
                ComplaintId = complaint.ComplaintId,
                Message = request.Approved
                    ? $"Your complaint {complaint.ComplaintNumber} has been resolved."
                    : $"Your complaint {complaint.ComplaintNumber} has been reopened."
            });

            if (!string.IsNullOrEmpty(complaint.AssignedWorkerId))
            {
                _db.Notifications.Add(new Notification
                {
                    UserId = complaint.AssignedWorkerId,
                    ComplaintId = complaint.ComplaintId,
                    Message = request.Approved
                        ? $"Resolution approved for {complaint.ComplaintNumber}."
                        : $"Resolution was not approved for {complaint.ComplaintNumber}. Please review the complaint."
                });
            }

            await _db.SaveChangesAsync();

            return Ok(new
            {
                message = request.Approved
                    ? "Resolution approved."
                    : "Complaint reopened.",
                complaint.ComplaintNumber,
                status = complaint.Status.ToString()
            });
        }


        // POST: api/admin/complaints/workers
        [HttpPost("workers")]
        public async Task<IActionResult> CreateWorker(
            CreateWorkerRequest request)
        {
            var existingUser = await _userManager
                .FindByEmailAsync(request.Email);

            if (existingUser != null)
            {
                return BadRequest(new
                {
                    message = "Email is already registered."
                });
            }

            var worker = new ApplicationUser
            {
                FullName = request.FullName,
                UserName = request.Email,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                Address = request.Address,
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(
                worker,
                request.Password
            );

            if (!createResult.Succeeded)
            {
                return BadRequest(new
                {
                    message = "Worker creation failed.",
                    errors = createResult.Errors.Select(
                        e => e.Description
                    )
                });
            }

            var roleResult = await _userManager.AddToRoleAsync(
                worker,
                "Worker"
            );

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(worker);

                return StatusCode(500, new
                {
                    message = "Could not assign Worker role."
                });
            }

            return Ok(new
            {
                message = "Worker account created successfully.",
                workerId = worker.Id,
                worker.FullName,
                worker.Email,
                role = "Worker"
            });
        }


    }
}
