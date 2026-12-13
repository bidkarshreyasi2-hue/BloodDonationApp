using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Serilog;
using BloodDonationApp.Data;
using BloodDonationApp.Models;

namespace BloodDonationApp.Hubs
{
    [Authorize]
    public class NotificationHub : Hub
    {
        private readonly ApplicationDbContext _context;

        public NotificationHub(ApplicationDbContext context)
        {
            _context = context;
        }

        public override async Task OnConnectedAsync()
        {
            var user = Context.User;
            var httpContext = Context.GetHttpContext();

            string? role = null;
            int? userId = null;

            // 1. Resolve from Authenticated ClaimsIdentity
            if (user?.Identity?.IsAuthenticated == true)
            {
                role = user.FindFirst(ClaimTypes.Role)?.Value ?? user.FindFirst("role")?.Value;
                var idStr = user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? user.FindFirst("sub")?.Value;
                if (int.TryParse(idStr, out int parsedId))
                {
                    userId = parsedId;
                }
            }

            // 2. Fallback to Session if claims did not populate ID/Role
            if ((string.IsNullOrEmpty(role) || userId == null) && httpContext?.Session != null)
            {
                var sessionRole = httpContext.Session.GetString("UserRole");
                if (!string.IsNullOrEmpty(sessionRole))
                {
                    if (sessionRole == "Admin")
                    {
                        role = httpContext.Session.GetString("AdminRole") ?? "Admin";
                        var adminIdStr = httpContext.Session.GetString("AdminId");
                        if (int.TryParse(adminIdStr, out int parsedAdminId))
                        {
                            userId = parsedAdminId;
                        }
                    }
                    else if (sessionRole == "User")
                    {
                        role = "Donor";
                        var donorIdStr = httpContext.Session.GetString("UserId");
                        if (int.TryParse(donorIdStr, out int parsedDonorId))
                        {
                            userId = parsedDonorId;
                        }
                    }
                }
            }

            // Reject if unauthenticated or missing identity
            if (string.IsNullOrEmpty(role) || userId == null)
            {
                Log.Warning("SignalR connection rejected: Unauthorized attempt on connection {ConnectionId}", Context.ConnectionId);
                Context.Abort();
                return;
            }

            Log.Information("SignalR connection established. ConnectionId: {ConnectionId}, userId: {UserId}, role: {Role}", 
                Context.ConnectionId, userId, role);

            // Join Admins group only for Admin or SuperAdmin
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase) || 
                string.Equals(role, "SuperAdmin", StringComparison.OrdinalIgnoreCase))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
                Log.Information("Added Connection {ConnectionId} to Admins group", Context.ConnectionId);
            }
            else
            {
                // Donor / User group
                string donorGroupName = $"Donor_{userId}";
                await Groups.AddToGroupAsync(Context.ConnectionId, donorGroupName);
                Log.Information("Added Connection {ConnectionId} to group {GroupName}", Context.ConnectionId, donorGroupName);

                // Add to BloodType group
                var donor = await _context.Donors.FindAsync(userId);
                if (donor != null && !string.IsNullOrEmpty(donor.BloodType))
                {
                    string bloodGroup = $"BloodType_{donor.BloodType.Trim().ToUpper().Replace(" ", "+")}";
                    await Groups.AddToGroupAsync(Context.ConnectionId, bloodGroup);
                    Log.Information("Added Connection {ConnectionId} to group {GroupName}", Context.ConnectionId, bloodGroup);
                }
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            Log.Information("SignalR connection disconnected. ConnectionId: {ConnectionId}, Exception: {Exception}", 
                Context.ConnectionId, exception?.Message);
            await base.OnDisconnectedAsync(exception);
        }
    }
}
