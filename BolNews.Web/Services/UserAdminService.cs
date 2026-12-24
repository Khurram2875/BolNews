using BolNews.Domain.Entities;
using BolNews.Domain.Common;
using BolNews.Persistence.Context;
using BolNews.Web.Interfaces;
using BolNews.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BolNews.Web.Services
{
    public class UserAdminService : IUserAdminService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly AppDbContext _context;

        public UserAdminService(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            AppDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        public async Task<List<UserWithRolesVM>> GetUsersWithRolesAsync(bool? isActive = true, string? currentUserId = null)
        {
            // Eliminates N+1 role lookups by loading users + role mappings in set-based queries.
            var usersQuery = _userManager.Users
                .AsNoTracking()
                .AsQueryable();

            if (isActive.HasValue)
                usersQuery = usersQuery.Where(u => u.EmailConfirmed == isActive.Value);

            var users = await usersQuery
                .Select(u => new { u.Id, u.FullName, u.Email, u.EmailConfirmed })
                .ToListAsync();

            // Keep the seeded System Admin account private from other admins,
            // while allowing the System Admin to see his own account.
            users = users
                .Where(u => !string.Equals(u.FullName, "System Admin", StringComparison.OrdinalIgnoreCase)
                            || u.Id == currentUserId)
                .ToList();

            var roleRows = await (
                from ur in _context.UserRoles.AsNoTracking()
                join r in _context.Roles.AsNoTracking() on ur.RoleId equals r.Id
                select new { ur.UserId, RoleName = r.Name }
            ).ToListAsync();

            var roleLookup = roleRows
                .GroupBy(x => x.UserId)
                .ToDictionary(g => g.Key, g => g.Where(x => !string.IsNullOrWhiteSpace(x.RoleName))
                                                 .Select(x => x.RoleName!)
                                                 .ToList());

            return users
                .Select(u => new UserWithRolesVM
                {
                    Id = u.Id,
                    FullName = u.FullName ?? string.Empty,
                    Email = u.Email ?? string.Empty,
                    EmailConfirmed = u.EmailConfirmed,
                    Roles = roleLookup.TryGetValue(u.Id, out var roles) ? roles : new List<string>()
                })
                .ToList();
        }

        public async Task<bool> SetUserActiveAsync(string userId, bool isActive)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return false;

            user.EmailConfirmed = isActive;
            var result = await _userManager.UpdateAsync(user);
            return result.Succeeded;
        }

        /// <summary>
        /// For a user who lost their phone: turns the second factor off and discards the old authenticator key and
        /// recovery codes. The user must set up the authenticator again at the next sign-in.
        /// </summary>
        public async Task<bool> ResetTwoFactorAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return false;

            var disabled = await _userManager.SetTwoFactorEnabledAsync(user, false);
            if (!disabled.Succeeded)
                return false;

            var reset = await _userManager.ResetAuthenticatorKeyAsync(user);
            if (!reset.Succeeded)
                return false;

            // Ends the user's other signed-in sessions.
            await _userManager.UpdateSecurityStampAsync(user);
            return true;
        }

        public async Task<(ApplicationUser? user, List<string> roles, IList<string> userRoles)> GetAssignRoleDataAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            var existingRoleNames = await _roleManager.Roles
                .AsNoTracking()
                .Select(r => r.Name!)
                .ToListAsync();
            var existingRoleSet = existingRoleNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var roles = Roles.SupportedRoleNames
                .Where(existingRoleSet.Contains)
                .ToList();

            if (user == null)
                return (null, roles, new List<string>());

            var userRoles = await (
                from ur in _context.UserRoles.AsNoTracking()
                join r in _context.Roles.AsNoTracking() on ur.RoleId equals r.Id
                where ur.UserId == user.Id && r.Name != null
                select r.Name!
            ).ToListAsync();

            return (user, roles, userRoles);
        }

        public async Task AssignSingleRoleAsync(string userId, string role)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return;

            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, role);
        }
        public async Task UpdateUserRolesAsync(string userId, List<string> selectedRoles)
        {
            var supportedRoleNames = Roles.SupportedRoleNames
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            selectedRoles = selectedRoles
                .Where(supportedRoleNames.Contains)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
                return;

            var currentRoles = await _userManager.GetRolesAsync(user);

            var rolesToAdd = selectedRoles
                .Except(currentRoles)
                .ToList();

            var rolesToRemove = currentRoles
                .Except(selectedRoles)
                .ToList();

            if (rolesToRemove.Any())
                await _userManager.RemoveFromRolesAsync(user, rolesToRemove);

            if (rolesToAdd.Any())
                await _userManager.AddToRolesAsync(user, rolesToAdd);
        }
    }
}
