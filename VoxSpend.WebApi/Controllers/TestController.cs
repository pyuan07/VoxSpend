using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using VoxSpend.Core.DTOs;
using VoxSpend.WebApi.Models.Common;
using System;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;
using VoxSpend.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using VoxSpend.Core.Services;
using System.Security.Claims;
using VoxSpend.Core.Interfaces.AI;

namespace VoxSpend.WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestController : ControllerBase
    {
        [HttpGet]
        public IActionResult Get()
        {
            return Ok("Hello World!");
        }

        private readonly IAiService _aiService;
        private readonly IAuthService _authService;
        private readonly ITransactionProcessingService _transactionProcessing;
        private readonly IConfiguration _configuration;

        public TestController(
            IAiService aiService, 
            ITransactionProcessingService transactionProcessing,
            IAuthService authService,
            IConfiguration configuration)
        {
            _aiService = aiService;
            _transactionProcessing = transactionProcessing;
            _configuration = configuration;
            _authService = authService;
        }

        [HttpPost("test-ai")]
        public async Task<IActionResult> TestAi([FromBody] TextInputRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Text))
            {
                return BadRequest("Input text cannot be empty");
            }

            var result = await _aiService.ProcessAsync<string>(request.Text, request.Prompt);

            if(result == null)
            {
                return BadRequest(ApiResponse.IsError("AI processing failed"));
            }

            return Ok(ApiResponse<string>.IsSuccess(result));
        }

        [HttpPost("extract")]
        [Authorize]
        public async Task<IActionResult> ExtractTransactionDetails([FromBody] TextInputRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Text))
            {
                return BadRequest("Input text cannot be empty");
            }

            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);
            var result = await _transactionProcessing.ExtractMultipleTransactionsAsync(request.Text, userId);

            return Ok(ApiResponse<IEnumerable<CreateTransactionDto>?>.IsSuccess(result));
        }

        [HttpPost("extract-github")]
        [Authorize]
        public async Task<IActionResult> ExtractTransactionDetailsWithGithub([FromBody] TextInputRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Text))
            {
                return BadRequest("Input text cannot be empty");
            }
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty);
            var result = await _transactionProcessing.ExtractMultipleTransactionsAsync(request.Text, userId);

            return Ok(ApiResponse<IEnumerable<CreateTransactionDto>?>.IsSuccess(result));
        }

        public class TextInputRequest
        {
            public string Text { get; set; }
            public string Prompt { get; set; }
        }
    }
}
