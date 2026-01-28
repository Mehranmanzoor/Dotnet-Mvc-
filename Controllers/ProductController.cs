using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using P2WebMVC.Data;
using P2WebMVC.Interfaces;
using P2WebMVC.Models.DomainModels;
using P2WebMVC.Models.JunctionModels;
using P2WebMVC.Models.ViewModels;
using P2WebMVC.Types;

namespace P2WebMVC.Controllers
{
    public class ProductController : Controller
    {
        private readonly SqlDbContext dbContext;
        private readonly ITokenService tokenService;

        public ProductController(SqlDbContext dbContext, ITokenService tokenService)
        {
            this.dbContext = dbContext;
            this.tokenService = tokenService;
        }

        /* ===============================
           PRODUCT LIST
        =============================== */

        [HttpGet]
        public async Task<IActionResult> Index(ProductCategory category = ProductCategory.All)
        {
            try
            {
                IQueryable<Product> query = dbContext.Products
                    .Where(p => p.IsActive && !p.IsDeleted);

                if (category != ProductCategory.All)
                {
                    query = query.Where(p => p.Category == category);
                }

                var products = await query.ToListAsync();

                var viewModel = new ProductViewModel
                {
                    Products = products
                };

                ViewBag.Category = category.ToString();
                return View(viewModel);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = ex.Message;
                return View("Error");
            }
        }

        /* ===============================
           PRODUCT DETAILS
        =============================== */

        [HttpGet]
        public async Task<IActionResult> Details(Guid productId)
        {
            try
            {
                var product = await dbContext.Products
                    .FirstOrDefaultAsync(p =>
                        p.ProductId == productId &&
                        p.IsActive &&
                        !p.IsDeleted);

                if (product == null)
                {
                    return NotFound();
                }

                var viewModel = new ProductViewModel
                {
                    Product = product
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = ex.Message;
                return View("Error");
            }
        }

        /* ===============================
           ADD TO CART
        =============================== */

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> AddToCart(Guid productId, int quantity = 1)
        {
            try
            {
                if (quantity <= 0)
                    quantity = 1;

                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                if (userId == null)
                    return Unauthorized();

                var product = await dbContext.Products
                    .FirstOrDefaultAsync(p =>
                        p.ProductId == productId &&
                        p.IsActive &&
                        !p.IsDeleted);

                if (product == null)
                    return NotFound();

                if (product.Stock < quantity)
                {
                    TempData["Message"] = "Insufficient stock available.";
                    return RedirectToAction("Details", new { productId });
                }

                decimal discountedPrice =
                    product.Price - (product.Price * product.Discount / 100);

                var cart = await dbContext.Carts
                    .Include(c => c.CartItems)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null)
                {
                    cart = new Cart
                    {
                        UserId = userId.Value,
                        CartValue = 0
                    };

                    await dbContext.Carts.AddAsync(cart);
                    await dbContext.SaveChangesAsync();
                }

                var existingItem = await dbContext.CartItems
                    .FirstOrDefaultAsync(ci =>
                        ci.CartId == cart.CartId &&
                        ci.ProductId == productId);

                if (existingItem == null)
                {
                    var cartItem = new CartItem
                    {
                        CartId = cart.CartId,
                        ProductId = productId,
                        Quantity = quantity
                    };

                    await dbContext.CartItems.AddAsync(cartItem);
                }
                else
                {
                    existingItem.Quantity += quantity;
                }

                cart.CartValue += discountedPrice * quantity;
                product.Stock -= quantity;
                product.Sold += quantity;

                await dbContext.SaveChangesAsync();

                return RedirectToAction("Cart", "User");
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = ex.Message;
                return View("Error");
            }
        }

        /* ===============================
           REMOVE FROM CART
        =============================== */

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> RemoveFromCart(Guid productId)
        {
            try
            {
                Guid? userId = HttpContext.Items["UserId"] as Guid?;
                if (userId == null)
                    return Unauthorized();

                var cart = await dbContext.Carts
                    .Include(c => c.CartItems)
                    .FirstOrDefaultAsync(c => c.UserId == userId);

                if (cart == null)
                    return RedirectToAction("Cart", "User");

                var cartItem = await dbContext.CartItems
                    .FirstOrDefaultAsync(ci =>
                        ci.CartId == cart.CartId &&
                        ci.ProductId == productId);

                if (cartItem != null)
                {
                    var product = await dbContext.Products.FindAsync(productId);
                    if (product != null)
                    {
                        decimal discountedPrice =
                            product.Price - (product.Price * product.Discount / 100);

                        cart.CartValue -= discountedPrice * cartItem.Quantity;
                        product.Stock += cartItem.Quantity;
                    }

                    dbContext.CartItems.Remove(cartItem);
                    await dbContext.SaveChangesAsync();
                }

                return RedirectToAction("Cart", "User");
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = ex.Message;
                return View("Error");
            }
        }
    }
}
