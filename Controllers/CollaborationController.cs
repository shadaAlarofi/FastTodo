
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using FastTodo.Models;

namespace FastTodo.Controllers
{
    public class CollaborationController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CollaborationController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Check if user owns the task or is an accepted member
        private bool CanAccessTask(int taskId, int userId)
        {
            bool isOwner = _context.Tasks.Any(t =>
                t.TaskId == taskId && t.UserId == userId);

            bool isMember = _context.TaskMembers.Any(m =>
                m.TaskId == taskId && m.UserId == userId);

            return isOwner || isMember;
        }

        // Shared Tasks - User
        public IActionResult SharedTasks()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Home");

            var tasks = _context.TaskMembers
                .Where(m => m.UserId == userId.Value)
                .Include(m => m.Task)
                    .ThenInclude(t => t.User)
                .Select(m => m.Task)
                .ToList();

            return View(tasks);
        }

        // Admin - View All Shared Tasks
        public IActionResult AdminSharedTasks()
        {
            var adminId = HttpContext.Session.GetInt32("AdminId");

            if (adminId == null)
                return RedirectToAction("Login", "Home");

            var tasks = _context.Tasks
                .Where(t =>
                    _context.TaskMembers.Any(m => m.TaskId == t.TaskId)
                    || _context.TaskInvitations.Any(i => i.TaskId == t.TaskId))
                .ToList();

            return View(tasks);
        }

        // Send Invitation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SendInvitation(int taskId, string email)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Home");

            var task = _context.Tasks.FirstOrDefault(t =>
                t.TaskId == taskId && t.UserId == userId.Value);

            if (task == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(email))
                return RedirectToAction("Details", "User",
                    new { id = taskId });

            var invitedUser = _context.Users.FirstOrDefault(u =>
                u.Email.ToLower() == email.Trim().ToLower());

            if (invitedUser == null ||
                invitedUser.UserId == userId.Value)
                return BadRequest("Invalid user.");

            bool alreadyMember = _context.TaskMembers.Any(m =>
                m.TaskId == taskId &&
                m.UserId == invitedUser.UserId);

            bool alreadyInvited = _context.TaskInvitations.Any(i =>
                i.TaskId == taskId &&
                i.InvitedUserId == invitedUser.UserId &&
                i.Status == "Pending");

            if (alreadyMember || alreadyInvited)
                return BadRequest("User is already invited or a member.");

            var invitation = new TaskInvitation
            {
                TaskId = taskId,
                InvitedUserId = invitedUser.UserId,
                InvitedByUserId = userId.Value,
                Status = "Pending"
            };

            _context.TaskInvitations.Add(invitation);
            _context.SaveChanges();

            return RedirectToAction("MyInvitations");
        }

        // My Invitations - User
        public IActionResult MyInvitations()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Home");

            var invitations = _context.TaskInvitations
                .Where(i =>
                    i.InvitedUserId == userId.Value &&
                    i.Status == "Pending")
                .Include(i => i.Task)
                .Include(i => i.InvitedByUser)
                .ToList();

            return View(invitations);
        }

        // Accept Invitation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AcceptInvitation(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Home");

            var invitation = _context.TaskInvitations.FirstOrDefault(i =>
                i.InvitationId == id &&
                i.InvitedUserId == userId.Value &&
                i.Status == "Pending");

            if (invitation == null)
                return NotFound();

            invitation.Status = "Accepted";

            bool isMember = _context.TaskMembers.Any(m =>
                m.TaskId == invitation.TaskId &&
                m.UserId == userId.Value);

            if (!isMember)
            {
                _context.TaskMembers.Add(new TaskMember
                {
                    TaskId = invitation.TaskId,
                    UserId = userId.Value
                });
            }

            _context.SaveChanges();

            return RedirectToAction("SharedTasks");
        }

        // Reject Invitation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RejectInvitation(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Home");

            var invitation = _context.TaskInvitations.FirstOrDefault(i =>
                i.InvitationId == id &&
                i.InvitedUserId == userId.Value &&
                i.Status == "Pending");

            if (invitation == null)
                return NotFound();

            invitation.Status = "Rejected";
            _context.SaveChanges();

            return RedirectToAction("MyInvitations");
        }

        // Display Task Comments - User and Admin
        public IActionResult TaskComments(int taskId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var adminId = HttpContext.Session.GetInt32("AdminId");

            bool isAdmin = adminId != null;

            if (userId == null && adminId == null)
                return RedirectToAction("Login", "Home");

            var task = _context.Tasks.FirstOrDefault(t =>
                t.TaskId == taskId);

            if (task == null)
                return NotFound();

            if (isAdmin)
            {
                bool isShared =
                    _context.TaskMembers.Any(m => m.TaskId == taskId)
                    || _context.TaskInvitations.Any(i => i.TaskId == taskId);

                if (!isShared)
                    return NotFound();
            }
            else if (!CanAccessTask(taskId, userId.Value))
            {
                return RedirectToAction("AccessDenied", "Home");
            }

            var comments = _context.Comments
                .Where(c => c.TaskId == taskId)
                .Include(c => c.User)
                .OrderBy(c => c.CreatedAt)
                .ToList();

            ViewBag.TaskId = taskId;
            ViewBag.TaskTitle = task.Title;
            ViewBag.IsAdmin = isAdmin;

            return View(comments);
        }

        // Add Comment - User Only
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddComment(int taskId, string content)
        {
            if (HttpContext.Session.GetInt32("AdminId") != null)
                return RedirectToAction("AccessDenied", "Home");

            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Home");

            if (!CanAccessTask(taskId, userId.Value))
                return RedirectToAction("AccessDenied", "Home");

            if (string.IsNullOrWhiteSpace(content))
                return RedirectToAction("TaskComments",
                    new { taskId = taskId });

            var comment = new Comment
            {
                TaskId = taskId,
                UserId = userId.Value,
                Content = content.Trim(),
                CreatedAt = DateTime.Now
            };

            _context.Comments.Add(comment);
            _context.SaveChanges();

            return RedirectToAction("TaskComments",
                new { taskId = taskId });
        }
    }
}
