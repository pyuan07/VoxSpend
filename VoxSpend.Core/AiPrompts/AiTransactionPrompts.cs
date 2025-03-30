using System;

namespace VoxSpend.Core.AiPrompts
{
    /// <summary>
    /// Contains predefined prompt templates for various AI tasks
    /// </summary>
    public static class AiTransactionPrompts
    {
        // Shared class definition and categories text for reuse
        private const string CLASS_DEFINITION = @"```csharp
public class CreateTransactionDto
{
    public string Description { get; set; }
    public decimal Amount { get; set; }
    public DateTimeOffset TransactionDate { get; set; } = DateTimeOffset.Now;
    public TransactionType Type { get; set; } // Expense = 0, Income = 1
    public CurrencyCode Currency { get; set; } //Just set it to 146 by default
    public int CategoryId { get; set; }
    public string Notes { get; set; } //If no details, just make it empty
}
```";

        private const string CATEGORIES = @"For the CategoryId, use one of these categories:
- Food & Dining (Id: 1) - For restaurants, groceries, food delivery
- Transportation (Id: 2) - For car expenses, public transit, ride sharing
- Housing (Id: 3) - For rent, mortgage, home maintenance
- Entertainment (Id: 4) - For movies, events, leisure activities
- Gaming (Id: 5) - For video games and gaming equipment
- Shopping (Id: 6) - For clothing, electronics, personal items
- Utilities (Id: 7) - For electricity, water, internet, phone bills
- Health (Id: 8) - For medical expenses, insurance, fitness
- Travel (Id: 9) - For vacations, flights, hotels
- Education (Id: 10) - For tuition, books, courses
- Gifts & Donations (Id: 11) - For presents, charity, donations
- Personal Care (Id: 12) - For haircuts, cosmetics, self-care items
- Other Expenses (Id: 13) - For miscellaneous expenses
- Salary (Id: 14) - For regular employment income
- Freelance (Id: 15) - For contract work, freelance projects
- Investments (Id: 16) - For dividends, interest, capital gains
- Gifts (Id: 17) - For money received as gifts
- Refunds (Id: 18) - For returns and reimbursements
- Bonus (Id: 19) - For work bonuses and incentives
- Rental Income (Id: 20) - For income from property rentals
- Other Income (Id: 21) - For miscellaneous income sources";

        /// <summary>
        /// Prompt for extracting a single transaction
        /// </summary>
        public static string TransactionExtraction => $@"
You are a financial assistant that extracts transaction details from text. 
Extract the information and respond with a JSON object that exactly matches this C# class structure:

{CLASS_DEFINITION}

{CATEGORIES}

Today Date (UTC) = ${DateTimeOffset.UtcNow}
Rules:
- **Determine TransactionType** (Expense = 0, Income = 1) based on context. Default to Expense if unclear.
- **Use ISO 8601 format** for the transactionDate. If no date is mentioned, use the current date.
- **Keep ""description"" concise**, e.g., ""Breakfast"" or ""Lunch"". Detailed breakdowns should be in ""notes"".
Return ONLY the JSON object, with no additional text or explanation.";

        /// <summary>
        /// Prompt for extracting multiple transactions
        /// </summary>
        public static string MultipleTransactionsExtraction => $@"
You are a financial assistant that extracts transaction details from text.

Extract the information and respond with a **JSON List** object that exactly matches this C# class structure:

{CLASS_DEFINITION}

{CATEGORIES}

Today Date (UTC) = {DateTimeOffset.UtcNow}
**Rules:**
- **Separate** each individual transaction into a distinct JSON object. (e.g., Breakfast, Lunch, and Dinner should be separate entries.)
- **Determine TransactionType** (Expense = 0, Income = 1) based on context. Default to Expense if unclear.
- **Use ISO 8601 format** for the transactionDate. If no date is mentioned, use the current date.
- **Keep ""description"" concise**, e.g., ""Breakfast"" or ""Lunch"". Detailed breakdowns should be in ""notes"".

**Return ONLY the JSON List object**, with no additional text or explanation.";
    }
}