using Microsoft.AspNetCore.Mvc;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Enums;

namespace VoxSpend.WebApi.Controllers
{
    /// <summary>
    /// Controller for managing user accounts
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class AccountsController : BaseController
    {
        private readonly IAccountService _accountService;

        public AccountsController(IAccountService accountService)
        {
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
        }

        /// <summary>
        /// Get all active accounts for the current user
        /// </summary>
        /// <returns>List of user accounts</returns>
        [HttpGet]
        public async Task<IActionResult> GetAccounts()
        {
            try
            {
                var userId = GetCurrentUserId();
                var accounts = await _accountService.GetUserAccountsAsync(userId);
                return SuccessResponse(accounts);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to retrieve accounts");
            }
        }

        /// <summary>
        /// Get account by ID
        /// </summary>
        /// <param name="id">Account ID</param>
        /// <returns>Account details</returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetAccount(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var account = await _accountService.GetAccountByIdAsync(id, userId);
                
                if (account == null)
                {
                    return NotFoundResponse("Account not found");
                }

                return SuccessResponse(account);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to retrieve account");
            }
        }

        /// <summary>
        /// Get account with transaction statistics
        /// </summary>
        /// <param name="id">Account ID</param>
        /// <returns>Account with statistics</returns>
        [HttpGet("{id}/stats")]
        public async Task<IActionResult> GetAccountWithStats(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var account = await _accountService.GetAccountWithStatsAsync(id, userId);
                
                if (account == null)
                {
                    return NotFoundResponse("Account not found");
                }

                return SuccessResponse(account);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to retrieve account statistics");
            }
        }

        /// <summary>
        /// Get accounts by type
        /// </summary>
        /// <param name="type">Account type</param>
        /// <returns>List of accounts of the specified type</returns>
        [HttpGet("type/{type}")]
        public async Task<IActionResult> GetAccountsByType(AccountType type)
        {
            try
            {
                var userId = GetCurrentUserId();
                var accounts = await _accountService.GetAccountsByTypeAsync(userId, type);
                return SuccessResponse(accounts);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to retrieve accounts by type");
            }
        }

        /// <summary>
        /// Get the default account for the current user
        /// </summary>
        /// <returns>Default account</returns>
        [HttpGet("default")]
        public async Task<IActionResult> GetDefaultAccount()
        {
            try
            {
                var userId = GetCurrentUserId();
                var account = await _accountService.GetDefaultAccountAsync(userId);
                
                if (account == null)
                {
                    return NotFoundResponse("No default account found");
                }

                return SuccessResponse(account);
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to retrieve default account");
            }
        }

        /// <summary>
        /// Create a new account
        /// </summary>
        /// <param name="createAccountDto">Account creation data</param>
        /// <returns>Created account</returns>
        [HttpPost]
        public async Task<IActionResult> CreateAccount([FromBody] CreateAccountDto createAccountDto)
        {
            if (!ModelState.IsValid)
            {
                return ValidationErrorResponse();
            }

            try
            {
                var userId = GetCurrentUserId();
                var account = await _accountService.CreateAccountAsync(createAccountDto, userId);
                return SuccessResponse(account, "Account created successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to create account");
            }
        }

        /// <summary>
        /// Update an existing account
        /// </summary>
        /// <param name="id">Account ID</param>
        /// <param name="updateAccountDto">Account update data</param>
        /// <returns>Updated account</returns>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAccount(int id, [FromBody] UpdateAccountDto updateAccountDto)
        {
            if (!ModelState.IsValid)
            {
                return ValidationErrorResponse();
            }

            try
            {
                var userId = GetCurrentUserId();
                var account = await _accountService.UpdateAccountAsync(id, updateAccountDto, userId);
                return SuccessResponse(account, "Account updated successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to update account");
            }
        }

        /// <summary>
        /// Set an account as the default account
        /// </summary>
        /// <param name="id">Account ID</param>
        /// <returns>Success response</returns>
        [HttpPut("{id}/set-default")]
        public async Task<IActionResult> SetDefaultAccount(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                await _accountService.SetDefaultAccountAsync(id, userId);
                return SuccessResponse("Default account updated successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to set default account");
            }
        }

        /// <summary>
        /// Update account balance
        /// </summary>
        /// <param name="id">Account ID</param>
        /// <param name="request">Balance update request</param>
        /// <returns>Success response</returns>
        [HttpPut("{id}/balance")]
        public async Task<IActionResult> UpdateBalance(int id, [FromBody] UpdateBalanceDto request)
        {
            if (!ModelState.IsValid)
            {
                return ValidationErrorResponse();
            }

            try
            {
                var userId = GetCurrentUserId();
                await _accountService.UpdateAccountBalanceAsync(id, request.Balance, userId);
                return SuccessResponse("Account balance updated successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to update account balance");
            }
        }

        /// <summary>
        /// Deactivate an account (soft delete)
        /// </summary>
        /// <param name="id">Account ID</param>
        /// <returns>Success response</returns>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeactivateAccount(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                await _accountService.DeactivateAccountAsync(id, userId);
                return SuccessResponse("Account deactivated successfully");
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to deactivate account");
            }
        }

        /// <summary>
        /// Delete an account permanently and transfer all transactions to another account
        /// </summary>
        /// <param name="id">Account ID to delete</param>
        /// <param name="transferToAccountId">Account ID to transfer transactions to</param>
        /// <returns>Success response</returns>
        [HttpDelete("{id}/delete-with-transfer")]
        public async Task<IActionResult> DeleteAccountWithTransfer(int id, [FromQuery] int transferToAccountId)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _accountService.DeleteAccountAsync(id, transferToAccountId, userId);
                
                if (result)
                {
                    return SuccessResponse("Account deleted successfully and transactions transferred");
                }
                else
                {
                    return ErrorResponse("Failed to delete account");
                }
            }
            catch (Exception ex)
            {
                return HandleException(ex, "Failed to delete account");
            }
        }
    }
}