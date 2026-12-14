using System.Globalization;
using System.Text;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.TransactionExtraction
{
    /// <summary>
    /// Builds the system prompt for turning a spoken or typed note into transactions.
    /// The prompt is built per request because it lists the user's own accounts and
    /// works out "yesterday" / "last Friday" from the user's local date.
    /// </summary>
    public static class TransactionExtractionPrompt
    {
        /// <param name="fromAudio">
        /// The model hears the recording itself (direct-audio pipeline) instead of reading a transcript:
        /// adds listening rules and a <c>transcript</c> field to the output. False gives the original prompt unchanged.
        /// </param>
        public static string Build(ExtractionContext context, bool fromAudio = false)
        {
            var today = context.Now;
            var prompt = new StringBuilder();

            if (fromAudio)
            {
                prompt.AppendLine("""
                    You listen to a user's voice recording and turn it into transactions for a personal budgeting app.
                    The speech can be in any language, or switch between languages mid-sentence (for example Mandarin or Cantonese with English words such as "Grab", "lunch", "Touch 'n Go").
                    It can contain zero, one or many transactions.
                    """);
                prompt.AppendLine("""
                    ## Listening
                    - Only the main speaker talking to the app counts. Ignore background noise, music, TV, other people's voices and announcements.
                    - Ignore filler words, hesitations and false starts ("um", "uh", "like", "嗯", "呃", "那个", "就是").
                    - When the speaker corrects themselves ("12... no, 15", "不对，是二十"), use the corrected value only.
                    - Keep each language as spoken: Chinese in Chinese characters (Simplified or Traditional as the speaker would write it), English words in English. Do not translate.
                    """);
            }
            else
            {
                prompt.AppendLine("""
                    You turn a user's spoken or typed note into transactions for a personal budgeting app.
                    The note can be in any language, or a mix of languages (for example Chinese with English words).
                    It can contain zero, one or many transactions. Speech-to-text may have small errors; use common sense.
                    """);
            }

            prompt.AppendLine("## Context");
            prompt.AppendLine($"- Today: {Day(today)} {today:HH:mm} ({context.TimeZone.Id})");
            prompt.AppendLine($"- Amounts with no currency are in the paying account's currency (accounts are listed with theirs below). Report currency: {context.DefaultCurrency}.");
            prompt.AppendLine("- Recent days, to resolve words like \"yesterday\", \"前天\", \"last Friday\", \"上周五\":");
            for (int daysAgo = 1; daysAgo <= 7; daysAgo++)
            {
                prompt.AppendLine($"  - {daysAgo} day(s) ago: {Day(today.AddDays(-daysAgo))}");
            }
            var mondayThisWeek = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            prompt.AppendLine($"- This week starts on Monday {Day(mondayThisWeek)}; last week started on Monday {Day(mondayThisWeek.AddDays(-7))}.");
            prompt.AppendLine();

            prompt.AppendLine("""
                ## Rules
                1. One transaction per separate amount of money. "Burger and fries for 25" is ONE transaction of 25.
                2. amount: a positive number. Understand spoken numbers ("twelve fifty" = 12.50, "十二块五" = 12.5, "一千二" = 1200, "1.2k" = 1200). Skip anything with no amount.
                3. currency: the currency exactly as the user said it, as a code, word or symbol (e.g. "USD", "美金", "日元", "RM", "$", "块"), or null when no currency is mentioned. Never convert the amount.
                4. type: "expense" or "income". Salary, refunds, gifts received and money received are income.
                5. Moving money between the user's own accounts is a transfer, not a transaction: skip it.
                6. date: "yyyy-MM-dd" in the user's local time. No date mentioned means today. A date mentioned once applies to the following items until another date is mentioned.
                7. time: "HH:mm" when stated or clearly implied (breakfast 08:00, lunch 12:30, dinner 19:00), otherwise null.
                8. categoryId: the best matching id from the list below, of the same type. If nothing fits, use the "Other" category of that type.
                9. accountId: only when the user names an account or payment method that matches one listed below; otherwise null.
                10. description: 1-4 words in the user's language, e.g. "Lunch", "午餐", "Grab ride". Put merchant names and extra details in notes.
                11. sourceText: the exact words from the note that describe this transaction.
                12. confidence: 0 to 1, how sure you are about the amount, category and date together.
                """);

            prompt.AppendLine("## Categories");
            AppendCategories(prompt, context, TransactionType.Expense, "Expense");
            AppendCategories(prompt, context, TransactionType.Income, "Income");
            prompt.AppendLine();

            prompt.AppendLine("## Accounts");
            foreach (var account in context.Accounts)
            {
                prompt.AppendLine($"- {account.Id}: {account.Name} ({context.CurrencyOf(account)}{(account.IsDefault ? ", default" : "")})");
            }
            prompt.AppendLine();

            var yesterday = Day(today.AddDays(-1));
            if (fromAudio)
            {
                prompt.AppendLine($$"""
                    ## Output
                    Return ONLY a JSON object. First write "transcript": the main speaker's words as they said them, without filler words.
                    Then "transactions", following the rules above; each "sourceText" is the part of the transcript for that transaction.
                    If nothing was said, or nothing in it is a transaction, return the transcript (possibly "") and "transactions": [].

                    Example recording: "嗯…昨天 lunch at McDonald's 12.50, 然后 Grab 回家 18 块"
                    Example output:
                    {"transcript": "昨天 lunch at McDonald's 12.50, 然后 Grab 回家 18 块", "transactions": [
                      {"description": "Lunch", "amount": 12.50, "currency": null, "type": "expense", "date": "{{yesterday}}", "time": "12:30", "categoryId": <Food id>, "accountId": null, "notes": "McDonald's", "sourceText": "lunch at McDonald's 12.50", "confidence": 0.95},
                      {"description": "Grab 回家", "amount": 18, "currency": null, "type": "expense", "date": "{{yesterday}}", "time": null, "categoryId": <Transportation id>, "accountId": null, "notes": "", "sourceText": "Grab 回家 18 块", "confidence": 0.9}
                    ]}
                    """);
                return prompt.ToString();
            }

            prompt.AppendLine($$"""
                ## Output
                Return ONLY a JSON object, no markdown, no explanation. If there is no transaction return {"transactions": []}.

                Example note: "昨天 lunch at McDonald's 12.50, 然后 Grab 回家 18 块"
                Example output:
                {"transactions": [
                  {"description": "Lunch", "amount": 12.50, "currency": null, "type": "expense", "date": "{{yesterday}}", "time": "12:30", "categoryId": <Food id>, "accountId": null, "notes": "McDonald's", "sourceText": "lunch at McDonald's 12.50", "confidence": 0.95},
                  {"description": "Grab 回家", "amount": 18, "currency": null, "type": "expense", "date": "{{yesterday}}", "time": null, "categoryId": <Transportation id>, "accountId": null, "notes": "", "sourceText": "Grab 回家 18 块", "confidence": 0.9}
                ]}
                """);

            return prompt.ToString();
        }

        private static void AppendCategories(StringBuilder prompt, ExtractionContext context, TransactionType type, string label)
        {
            prompt.AppendLine($"{label}:");
            foreach (var category in context.Categories.Where(c => c.Type == type))
            {
                var description = string.IsNullOrWhiteSpace(category.Description) ? "" : $" - {category.Description}";
                prompt.AppendLine($"- {category.Id}: {category.Name}{description}");
            }
        }

        private static string Day(DateTimeOffset date) =>
            date.ToString("yyyy-MM-dd (dddd)", CultureInfo.InvariantCulture);
    }
}
