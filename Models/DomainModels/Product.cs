using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using P2WebMVC.Models.JunctionModels;
using P2WebMVC.Types;

namespace P2WebMVC.Models.DomainModels
{
    public class Product
    {
        [Key]
        public Guid ProductId { get; set; } = Guid.NewGuid();

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        public string? ImageUrl { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Range(0, 100)]
        public decimal Discount { get; set; } = 0;

        public string? ReasonForDiscount { get; set; }

        [Required]
        public int Stock { get; set; }

        public int Rating { get; set; } = 0;

        public int Sold { get; set; } = 0;

        [Required]
        public ProductCategory Category { get; set; } = ProductCategory.All;

        /* Food-Specific Fields */

        public string? Weight { get; set; }        // 50g, 100g, 250g
        public string? Origin { get; set; }        // Kashmir, Iran, Saudi
        public string? QualityGrade { get; set; }  // Premium, AAA
        public bool IsOrganic { get; set; } = false;
        public string? ShelfLife { get; set; }     // 12 months
        public DateTime? ExpiryDate { get; set; }

        /* Navigation */

        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

        /* System Flags */

        public bool IsDeleted { get; set; } = false;
        public bool IsActive { get; set; } = true;

        /* Audit */

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
