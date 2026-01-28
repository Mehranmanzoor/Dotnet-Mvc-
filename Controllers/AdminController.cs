using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using P2WebMVC.Data;
using P2WebMVC.Interfaces;
using P2WebMVC.Models.DomainModels;
using P2WebMVC.Models.ViewModels;
using P2WebMVC.Types;

namespace P2WebMVC.Controllers
{
    public class AdminController : Controller
    {
        private readonly SqlDbContext dbContext;
        private readonly ITokenService tokenService;
        private readonly ICloudinaryService cloudinary;

        public AdminController(
            SqlDbContext dbContext,
            ITokenService tokenService,
            ICloudinaryService cloudinary)
        {
            this.dbContext = dbContext;
            this.tokenService = tokenService;
            this.cloudinary = cloudinary;
        }

        /* =========================
           DASHBOARD
        ========================= */

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            try
            {
                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                var user = await dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId);

                if (user == null || user.Role == Role.User)
                    return RedirectToAction("Login", "User");

                ViewBag.TotalUsers = await dbContext.Users.CountAsync();
                ViewBag.TotalOrders = await dbContext.Orders.CountAsync();
                ViewBag.TotalProducts = await dbContext.Products.CountAsync();
                ViewBag.TotalRevenue = await dbContext.Orders.SumAsync(o => o.TotalPrice);
                ViewBag.Username = user.Username;

                return View();
            }
            catch
            {
                TempData["ErrorMessage"] = "Something went wrong!";
                return View();
            }
        }

        /* =========================
           CREATE PRODUCT
        ========================= */

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> CreateProduct()
        {
            Guid? userId = HttpContext.Items["UserId"] as Guid?;
            var user = await dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null || user.Role == Role.User)
                return RedirectToAction("Login", "User");

            ViewBag.CategoryList = new SelectList(Enum.GetValues(typeof(ProductCategory)));
            return View();
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> CreateProduct(Product product, IFormFile? ImageFile)
        {
            try
            {
                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                var user = await dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId);

                if (user == null || user.Role == Role.User)
                    return RedirectToAction("Login", "User");

                ViewBag.CategoryList = new SelectList(Enum.GetValues(typeof(ProductCategory)));

                if (!ModelState.IsValid)
                    return View(product);

                if (ImageFile != null && ImageFile.Length > 0)
                {
                    var imageUrl = await cloudinary.UploadImageAsync(ImageFile);
                    if (string.IsNullOrEmpty(imageUrl))
                    {
                        ViewBag.ErrorMessage = "Image upload failed.";
                        return View(product);
                    }
                    product.ImageUrl = imageUrl;
                }

                product.CreatedAt = DateTime.UtcNow;
                product.UpdatedAt = DateTime.UtcNow;
                product.IsActive = true;
                product.IsDeleted = false;

                await dbContext.Products.AddAsync(product);
                await dbContext.SaveChangesAsync();

                TempData["Message"] = "Product created successfully!";
                return RedirectToAction(nameof(ProductList));
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = ex.Message;
                return View("Error");
            }
        }

        /* =========================
           PRODUCT LIST
        ========================= */

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> ProductList()
        {
            try
            {
                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                var user = await dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId);

                if (user == null || user.Role == Role.User)
                    return RedirectToAction("Login", "User");

                var products = await dbContext.Products.ToListAsync();

                var viewModel = new ProductViewModel
                {
                    Products = products
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = ex.Message;
                return View("Error");
            }
        }

        /* =========================
           DELETE (SOFT)
        ========================= */

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> DeleteProduct(Guid productId)
        {
            Guid? userId = HttpContext.Items["UserId"] as Guid?;
            var user = await dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null || user.Role == Role.User)
                return RedirectToAction("Login", "User");

            var product = await dbContext.Products.FindAsync(productId);
            if (product == null)
                return NotFound();

            product.IsActive = !product.IsActive;
            product.IsDeleted = !product.IsDeleted;
            product.UpdatedAt = DateTime.UtcNow;

            await dbContext.SaveChangesAsync();

            TempData["Message"] = "Product status updated successfully!";
            return RedirectToAction(nameof(ProductList));
        }

        /* =========================
           EDIT PRODUCT
        ========================= */

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> EditProduct(Guid productId)
        {
            Guid? userId = HttpContext.Items["UserId"] as Guid?;
            var user = await dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null || user.Role == Role.User)
                return RedirectToAction("Login", "User");

            var product = await dbContext.Products.FindAsync(productId);
            if (product == null)
                return NotFound();

            ViewBag.CategoryList = new SelectList(Enum.GetValues(typeof(ProductCategory)));
            return View(product);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> EditProduct(Product model, Guid productId)
        {
            try
            {
                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                var user = await dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId);

                if (user == null || user.Role == Role.User)
                    return RedirectToAction("Login", "User");

                var product = await dbContext.Products.FindAsync(productId);
                if (product == null)
                    return NotFound();

                product.Name = model.Name;
                product.Description = model.Description;
                product.Price = model.Price;
                product.Discount = model.Discount;
                product.Stock = model.Stock;
                product.Weight = model.Weight;
                product.Category = model.Category;
                product.ReasonForDiscount = model.ReasonForDiscount;
                product.IsActive = model.IsActive;
                product.UpdatedAt = DateTime.UtcNow;

                await dbContext.SaveChangesAsync();

                TempData["Message"] = "Product updated successfully!";
                return RedirectToAction(nameof(ProductList));
            }
            catch
            {
                TempData["ErrorMessage"] = "Something went wrong!";
                return RedirectToAction(nameof(ProductList));
            }
        }

        /* =========================
           ORDERS
        ========================= */

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> OrderList()
        {
            try
            {
                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                var user = await dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId);

                if (user == null || user.Role == Role.User)
                    return RedirectToAction("Login", "User");

                var orders = await dbContext.Orders
                    .Include(o => o.Address)
                    .ToListAsync();

                return View(new OrderViewModel { Orders = orders });
            }
            catch
            {
                TempData["ErrorMessage"] = "Something went wrong!";
                return View();
            }
        }

        /* =========================
           USERS
        ========================= */

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> UserDb()
        {
            try
            {
                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                var user = await dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId);

                if (user == null || user.Role == Role.User)
                    return RedirectToAction("Login", "User");

                var users = await dbContext.Users
                    .Include(u => u.Orders)
                    .Include(u => u.Cart)
                    .ToListAsync();

                return View(new UserViewModel { Users = users });
            }
            catch
            {
                TempData["ErrorMessage"] = "Something went wrong!";
                return View();
            }
        }
    }
}
