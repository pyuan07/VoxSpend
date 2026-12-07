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

            builder.Property(c => c.Symbol)
                .HasMaxLength(10)
                .HasDefaultValue("");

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
        private static void SeedDefaultCategories(EntityTypeBuilder<Category> builder)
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
                // Expense Categories (100-199)
                new Category {
                    Id = 101,
                    Name = "Food & Dining",
                    Icon = "utensils",
                    Color = "#FF5733",
                    Symbol = "🍽️",
                    Description = "Restaurants, groceries, and food delivery",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 102,
                    Name = "Transportation",
                    Icon = "car-front",
                    Color = "#33A8FF",
                    Symbol = "🚗",
                    Description = "Car expenses, public transit, and ride sharing",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 103,
                    Name = "Housing",
                    Icon = "house",
                    Color = "#33FF57",
                    Symbol = "🏠",
                    Description = "Rent, mortgage, and home maintenance",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 104,
                    Name = "Entertainment",
                    Icon = "clapperboard",
                    Color = "#D133FF",
                    Symbol = "🎬",
                    Description = "Movies, events, and leisure activities",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 105,
                    Name = "Gaming",
                    Icon = "gamepad-2",
                    Color = "#FF33E9",
                    Symbol = "🎮",
                    Description = "Video games and gaming equipment",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 106,
                    Name = "Shopping",
                    Icon = "shopping-cart",
                    Color = "#33FFE3",
                    Symbol = "🛒",
                    Description = "Clothing, electronics, and personal items",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 107,
                    Name = "Utilities",
                    Icon = "utility-pole",
                    Color = "#FFD133",
                    Symbol = "⚡",
                    Description = "Electricity, water, internet, and phone bills",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 108,
                    Name = "Health",
                    Icon = "heart-handshake",
                    Color = "#FF3352",
                    Symbol = "🏥",
                    Description = "Medical expenses, insurance, and fitness",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 109,
                    Name = "Travel",
                    Icon = "baggage-claim",
                    Color = "#3352FF",
                    Symbol = "✈️",
                    Description = "Vacations, flights, and hotels",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 110,
                    Name = "Education",
                    Icon = "graduation-cap",
                    Color = "#52FF33",
                    Symbol = "📚",
                    Description = "Tuition, books, and courses",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 111,
                    Name = "Gifts & Donations",
                    Icon = "gift",
                    Color = "#FF9933",
                    Symbol = "🎁",
                    Description = "Presents, charity, and donations",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 112,
                    Name = "Personal Care",
                    Icon = "smile",
                    Color = "#FF33A8",
                    Symbol = "💅",
                    Description = "Haircuts, cosmetics, and self-care items",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 113,
                    Name = "Insurance",
                    Icon = "shield",
                    Color = "#4A90E2",
                    Symbol = "🛡️",
                    Description = "Health, auto, life, and other insurance premiums",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 114,
                    Name = "Subscriptions",
                    Icon = "smartphone",
                    Color = "#9013FE",
                    Symbol = "📱",
                    Description = "Netflix, Spotify, software subscriptions",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 115,
                    Name = "Taxes",
                    Icon = "receipt",
                    Color = "#FF6D00",
                    Symbol = "📄",
                    Description = "Income tax, property tax, and other taxes",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 116,
                    Name = "Debt Payments",
                    Icon = "credit-card",
                    Color = "#D32F2F",
                    Symbol = "💳",
                    Description = "Loan payments, credit card payments",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 117,
                    Name = "Savings",
                    Icon = "landmark",
                    Color = "#388E3C",
                    Symbol = "🏦",
                    Description = "Emergency fund, retirement contributions",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },
                new Category {
                    Id = 199,
                    Name = "Other Expenses",
                    Icon = "circle-dollar-sign",
                    Color = "#BBBBBB",
                    Symbol = "📦",
                    Description = "Miscellaneous expenses",
                    Type = TransactionType.Expense,
                    IsSystem = true
                },

                // Income Categories (200-299)
                new Category {
                    Id = 201,
                    Name = "Salary",
                    Icon = "briefcase-business",
                    Color = "#4CAF50",
                    Symbol = "💼",
                    Description = "Regular employment income",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 202,
                    Name = "Freelance",
                    Icon = "briefcase",
                    Color = "#009688",
                    Symbol = "💻",
                    Description = "Contract work and freelance projects",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 203,
                    Name = "Investments",
                    Icon = "trending-up",
                    Color = "#9C27B0",
                    Symbol = "📈",
                    Description = "Dividends, interest, and capital gains",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 204,
                    Name = "Gifts",
                    Icon = "gift",
                    Color = "#E91E63",
                    Symbol = "🎉",
                    Description = "Money received as gifts",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 205,
                    Name = "Refunds",
                    Icon = "arrow-down-to-line",
                    Color = "#03A9F4",
                    Symbol = "💸",
                    Description = "Returns and reimbursements",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 206,
                    Name = "Bonus",
                    Icon = "ticket-check",
                    Color = "#FFC107",
                    Symbol = "⭐",
                    Description = "Work bonuses and incentives",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 207,
                    Name = "Rental Income",
                    Icon = "house-plus",
                    Color = "#795548",
                    Symbol = "🏢",
                    Description = "Income from property rentals",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 208,
                    Name = "Business Income",
                    Icon = "briefcase-business",
                    Color = "#607D8B",
                    Symbol = "🏪",
                    Description = "Income from business operations",
                    Type = TransactionType.Income,
                    IsSystem = true
                },
                new Category {
                    Id = 299,
                    Name = "Other Income",
                    Icon = "arrow-up-from-line",
                    Color = "#607D8B",
                    Symbol = "💰",
                    Description = "Miscellaneous income sources",
                    Type = TransactionType.Income,
                    IsSystem = true
                }
            };
        }
    }
} 