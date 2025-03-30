using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Configurations
{
    /// <summary>
    /// Configuration class for Category entity
    /// </summary>
    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            // Primary key
            builder.HasKey(c => c.Id);

            // Property configurations
            builder.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(c => c.Description)
                .HasMaxLength(200);

            builder.Property(c => c.Icon)
                .HasMaxLength(50);

            builder.Property(c => c.Color)
                .HasMaxLength(50);

            builder.Property(c => c.IsSystem)
                .IsRequired()
                .HasDefaultValue(false);

            // Relationships
            builder.HasMany(c => c.Transactions)
                .WithOne(t => t.Category)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Cascade);

            // Indexes
            builder.HasIndex(c => new { c.Name, c.UserId })
                .IsUnique();

            // Default data
            SeedDefaultCategories(builder);
        }

        /// <summary>
        /// Seeds default categories
        /// </summary>
        private void SeedDefaultCategories(EntityTypeBuilder<Category> builder)
        {
            builder.HasData(DefaultCategories.GetSeedData());
        }
    }

    public static class DefaultCategories
    {
        public static IEnumerable<Category> GetSeedData()
        {
            return new List<Category>
            {
                // Expense Categories
                new Category {
                    Id = 1,
                    Name = "Food & Dining",
                    Icon = "restaurant",
                    Color = "#FF5733",
                    Description = "Restaurants, groceries, and food delivery",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 2,
                    Name = "Transportation",
                    Icon = "directions_car",
                    Color = "#33A8FF",
                    Description = "Car expenses, public transit, and ride sharing",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 3,
                    Name = "Housing",
                    Icon = "home",
                    Color = "#33FF57",
                    Description = "Rent, mortgage, and home maintenance",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 4,
                    Name = "Entertainment",
                    Icon = "movie",
                    Color = "#D133FF",
                    Description = "Movies, events, and leisure activities",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 5,
                    Name = "Gaming",
                    Icon = "sports_esports",
                    Color = "#FF33E9",
                    Description = "Video games and gaming equipment",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 6,
                    Name = "Shopping",
                    Icon = "shopping_cart",
                    Color = "#33FFE3",
                    Description = "Clothing, electronics, and personal items",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 7,
                    Name = "Utilities",
                    Icon = "power",
                    Color = "#FFD133",
                    Description = "Electricity, water, internet, and phone bills",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 8,
                    Name = "Health",
                    Icon = "local_hospital",
                    Color = "#FF3352",
                    Description = "Medical expenses, insurance, and fitness",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 9,
                    Name = "Travel",
                    Icon = "flight",
                    Color = "#3352FF",
                    Description = "Vacations, flights, and hotels",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 10,
                    Name = "Education",
                    Icon = "school",
                    Color = "#52FF33",
                    Description = "Tuition, books, and courses",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 11,
                    Name = "Gifts & Donations",
                    Icon = "card_giftcard",
                    Color = "#FF9933",
                    Description = "Presents, charity, and donations",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 12,
                    Name = "Personal Care",
                    Icon = "spa",
                    Color = "#FF33A8",
                    Description = "Haircuts, cosmetics, and self-care items",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 13,
                    Name = "Other Expenses",
                    Icon = "more_horiz",
                    Color = "#BBBBBB",
                    Description = "Miscellaneous expenses",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
        
                // Income Categories
                new Category {
                    Id = 14,
                    Name = "Salary",
                    Icon = "work",
                    Color = "#4CAF50",
                    Description = "Regular employment income",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 15,
                    Name = "Freelance",
                    Icon = "computer",
                    Color = "#009688",
                    Description = "Contract work and freelance projects",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 16,
                    Name = "Investments",
                    Icon = "trending_up",
                    Color = "#9C27B0",
                    Description = "Dividends, interest, and capital gains",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 17,
                    Name = "Gifts",
                    Icon = "redeem",
                    Color = "#E91E63",
                    Description = "Money received as gifts",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 18,
                    Name = "Refunds",
                    Icon = "assignment_return",
                    Color = "#03A9F4",
                    Description = "Returns and reimbursements",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 19,
                    Name = "Bonus",
                    Icon = "star",
                    Color = "#FFC107",
                    Description = "Work bonuses and incentives",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 20,
                    Name = "Rental Income",
                    Icon = "apartment",
                    Color = "#795548",
                    Description = "Income from property rentals",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 21,
                    Name = "Other Income",
                    Icon = "attach_money",
                    Color = "#607D8B",
                    Description = "Miscellaneous income sources",
                    Type = TransactionType.Income,
                    IsSystem = true
                }
            };
        }
    }
} 