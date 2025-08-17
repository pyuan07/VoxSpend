namespace VoxSpend.Core.DTOs
{
    /// <summary>
    /// Transfer request DTO for API endpoints (matches frontend interface)
    /// </summary>
    public class TransferRequestDto
    {
        public int FromAccountId { get; set; }
        public int ToAccountId { get; set; }
        public decimal? Amount { get; set; } // For amount-based transfers
        public decimal? CustomExchangeRate { get; set; }
        public string? Description { get; set; }
        public string? TransferType { get; set; }
        public bool? TransferBalance { get; set; } // For delete operations
        public bool? TransferTransactions { get; set; } // For delete operations
        public string? TransferDate { get; set; } // User's intended transfer date in ISO format
    }
}