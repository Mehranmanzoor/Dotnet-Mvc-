using System;
using Microsoft.EntityFrameworkCore;
using P2WebMVC.Types;
using P2WebMVC.Models;

namespace P2WebMVC.Data
{
    public static class AdminSeeder
    {
        public static async Task MakeAdminAsync(SqlDbContext context)
        {
            var email = "mehranmanzoor96@gmail.com";

            var user = await context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            // If no user exists with this email, create one with a safe default password
            if (user == null)
            {
                var admin = new User
                {
                    Username = "admin",
                    Email = email,
                    Password = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                    Role = Role.Admin,
                    DateCreated = DateTime.UtcNow,
                    DateModified = DateTime.UtcNow
                };

                await context.Users.AddAsync(admin);
                await context.SaveChangesAsync();
                return;
            }

            if (user.Role != Role.Admin)
            {
                user.Role = Role.Admin;
                user.DateModified = DateTime.UtcNow;
                await context.SaveChangesAsync();
            }
        }
    }
}
