using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System.Security.Claims;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.DTOs;
using VoxSpend.WebApi.Controllers;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.Tests.Unit.Controllers
{
    [TestFixture]
    public class TransferControllerTests
    {
        private Mock<ITransferService> _mockTransferService = null!;
        private TransferController _controller = null!;
        private readonly Guid _testUserId = Guid.NewGuid();

        [SetUp]
        public void Setup()
        {
            _mockTransferService = new Mock<ITransferService>();
            _controller = new TransferController(_mockTransferService.Object);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, _testUserId.ToString())
            };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            var principal = new ClaimsPrincipal(identity);
            
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            };
        }

        [Test]
        public async Task ExecuteTransfer_ValidSameCurrencyTransfer_ReturnsSuccess()
        {
            // Arrange
            var request = new TransferRequestDto
            {
                FromAccountId = 1,
                ToAccountId = 2,
                Amount = 100.00m,
                Description = "Test transfer"
            };

            var expectedResult = new TransferResult
            {
                Success = true,
                Message = "Transfer completed successfully",
                BalanceTransferred = 100.00m,
                ConvertedBalance = 100.00m,
                ExchangeRateUsed = null
            };

            _mockTransferService
                .Setup(s => s.TransferTransactionsAsync(It.IsAny<TransferRequest>()))
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _controller.ExecuteTransfer(request);

            // Assert
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)okResult.Value!;
            
            Assert.That(response.Success, Is.True);
            Assert.That(response.Data!.Message, Is.EqualTo(expectedResult.Message));
            Assert.That(response.Data.BalanceTransferred, Is.EqualTo(expectedResult.BalanceTransferred));
            Assert.That(response.Data.ConvertedBalance, Is.EqualTo(expectedResult.ConvertedBalance));
        }

        [Test]
        public async Task ExecuteTransfer_ValidCrossCurrencyTransfer_ReturnsSuccess()
        {
            // Arrange
            var request = new TransferRequestDto
            {
                FromAccountId = 1,
                ToAccountId = 2,
                Amount = 100.00m,
                CustomExchangeRate = 3.287m,
                Description = "Cross-currency transfer"
            };

            var expectedResult = new TransferResult
            {
                Success = true,
                Message = "Transfer completed successfully",
                BalanceTransferred = 100.00m,
                ConvertedBalance = 328.70m,
                ExchangeRateUsed = 3.287m
            };

            _mockTransferService
                .Setup(s => s.TransferTransactionsAsync(It.IsAny<TransferRequest>()))
                .ReturnsAsync(expectedResult);

            // Act
            var result = await _controller.ExecuteTransfer(request);

            // Assert
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)okResult.Value!;
            
            Assert.That(response.Success, Is.True);
            Assert.That(response.Data!.ExchangeRateUsed, Is.EqualTo(expectedResult.ExchangeRateUsed));

            _mockTransferService.Verify(s => s.TransferTransactionsAsync(
                It.Is<TransferRequest>(r => 
                    r.CustomExchangeRate == request.CustomExchangeRate &&
                    r.FromAccountId == request.FromAccountId &&
                    r.ToAccountId == request.ToAccountId &&
                    r.Amount == request.Amount &&
                    r.TransferType == "MoneyTransfer"
                )), Times.Once);
        }

        [Test]
        public async Task ExecuteTransfer_ZeroAmount_ReturnsBadRequest()
        {
            // Arrange
            var request = new TransferRequestDto
            {
                FromAccountId = 1,
                ToAccountId = 2,
                Amount = 0m
            };

            // Act
            var result = await _controller.ExecuteTransfer(request);

            // Assert
            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)badResult.Value!;
            
            Assert.That(response.Success, Is.False);
            Assert.That(response.Message, Is.EqualTo("Transfer amount must be greater than zero"));

            _mockTransferService.Verify(s => s.TransferTransactionsAsync(It.IsAny<TransferRequest>()), Times.Never);
        }

        [Test]
        public async Task ExecuteTransfer_NegativeAmount_ReturnsBadRequest()
        {
            // Arrange
            var request = new TransferRequestDto
            {
                FromAccountId = 1,
                ToAccountId = 2,
                Amount = -50.00m
            };

            // Act
            var result = await _controller.ExecuteTransfer(request);

            // Assert
            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)badResult.Value!;
            
            Assert.That(response.Success, Is.False);
            Assert.That(response.Message, Is.EqualTo("Transfer amount must be greater than zero"));
        }

        [Test]
        public async Task ExecuteTransfer_SameAccount_ReturnsBadRequest()
        {
            // Arrange
            var request = new TransferRequestDto
            {
                FromAccountId = 1,
                ToAccountId = 1,
                Amount = 100.00m
            };

            // Act
            var result = await _controller.ExecuteTransfer(request);

            // Assert
            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)badResult.Value!;
            
            Assert.That(response.Success, Is.False);
            Assert.That(response.Message, Is.EqualTo("Cannot transfer to the same account"));
        }

        [Test]
        public async Task ExecuteTransfer_ServiceReturnsFailure_ReturnsBadRequest()
        {
            // Arrange
            var request = new TransferRequestDto
            {
                FromAccountId = 1,
                ToAccountId = 2,
                Amount = 100.00m
            };

            var failureResult = new TransferResult
            {
                Success = false,
                Message = "Insufficient balance",
                ErrorDetails = "Account balance is too low"
            };

            _mockTransferService
                .Setup(s => s.TransferTransactionsAsync(It.IsAny<TransferRequest>()))
                .ReturnsAsync(failureResult);

            // Act
            var result = await _controller.ExecuteTransfer(request);

            // Assert
            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)badResult.Value!;
            
            Assert.That(response.Success, Is.False);
            Assert.That(response.Message, Is.EqualTo(failureResult.Message));
            Assert.That(response.Data!.Success, Is.False);
            Assert.That(response.Data.Message, Is.EqualTo(failureResult.Message));
        }

        [Test]
        public async Task ExecuteTransfer_ServiceThrowsException_ReturnsServerError()
        {
            // Arrange
            var request = new TransferRequestDto
            {
                FromAccountId = 1,
                ToAccountId = 2,
                Amount = 100.00m
            };

            _mockTransferService
                .Setup(s => s.TransferTransactionsAsync(It.IsAny<TransferRequest>()))
                .ThrowsAsync(new Exception("Database connection error"));

            // Act
            var result = await _controller.ExecuteTransfer(request);

            // Assert
            Assert.That(result.Result, Is.InstanceOf<ObjectResult>());
            var objectResult = (ObjectResult)result.Result!;
            Assert.That(objectResult.StatusCode, Is.EqualTo(StatusCodes.Status500InternalServerError));
            var response = (ApiResponse)objectResult.Value!;

            Assert.That(response.Success, Is.False);
            Assert.That(response.Message, Is.EqualTo("Failed to execute transfer"));
        }

        [Test]
        public async Task ExecuteTransfer_ValidRequestMapsToInternalRequest_CorrectMapping()
        {
            // Arrange
            var request = new TransferRequestDto
            {
                FromAccountId = 5,
                ToAccountId = 10,
                Amount = 250.75m,
                CustomExchangeRate = 1.25m,
                Description = "Payment for services"
            };

            var expectedResult = new TransferResult
            {
                Success = true,
                Message = "Transfer completed"
            };

            _mockTransferService
                .Setup(s => s.TransferTransactionsAsync(It.IsAny<TransferRequest>()))
                .ReturnsAsync(expectedResult);

            // Act
            await _controller.ExecuteTransfer(request);

            // Assert
            _mockTransferService.Verify(s => s.TransferTransactionsAsync(
                It.Is<TransferRequest>(r => 
                    r.UserId == _testUserId &&
                    r.FromAccountId == request.FromAccountId &&
                    r.ToAccountId == request.ToAccountId &&
                    r.Amount == request.Amount &&
                    r.CustomExchangeRate == request.CustomExchangeRate &&
                    r.Description == request.Description &&
                    r.TransferType == "MoneyTransfer"
                )), Times.Once);
        }

        [Test]
        public async Task GetTransferHistory_ValidRequest_ReturnsHistory()
        {
            // Arrange
            var expectedHistory = new List<TransferSummary>
            {
                new() { TransferPairId = Guid.NewGuid(), FromAmount = 100, ToAmount = 328.7m },
                new() { TransferPairId = Guid.NewGuid(), FromAmount = 50, ToAmount = 50 }
            };

            _mockTransferService
                .Setup(s => s.GetTransferHistoryAsync(_testUserId))
                .ReturnsAsync(expectedHistory);

            // Act
            var result = await _controller.GetTransferHistory();

            // Assert
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<IReadOnlyList<TransferSummary>>)okResult.Value!;
            
            Assert.That(response.Success, Is.True);
            Assert.That(response.Data!.Count, Is.EqualTo(expectedHistory.Count));
            Assert.That(response.Data[0].TransferPairId, Is.EqualTo(expectedHistory[0].TransferPairId));
            Assert.That(response.Message!.Contains($"{expectedHistory.Count} transfer records"), Is.True);
        }

        [Test]
        public async Task GetTransferHistory_ServiceThrowsException_ReturnsServerError()
        {
            // Arrange
            _mockTransferService
                .Setup(s => s.GetTransferHistoryAsync(_testUserId))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.GetTransferHistory();

            // Assert
            Assert.That(result.Result, Is.InstanceOf<ObjectResult>());
            var objectResult = (ObjectResult)result.Result!;
            Assert.That(objectResult.StatusCode, Is.EqualTo(StatusCodes.Status500InternalServerError));
            var response = (ApiResponse)objectResult.Value!;

            Assert.That(response.Success, Is.False);
            Assert.That(response.Message, Is.EqualTo("Failed to get transfer history"));
        }
    
        [Test]
        public async Task ExecuteTransfer_InvalidTransferDate_ReturnsBadRequestWithoutCallingTheService()
        {
            var request = new TransferRequestDto { FromAccountId = 1, ToAccountId = 2, Amount = 10m, TransferDate = "not-a-date" };

            var result = await _controller.ExecuteTransfer(request);

            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
            var response = (ApiResponse<TransferResult>)((BadRequestObjectResult)result.Result!).Value!;
            Assert.That(response.Message, Is.EqualTo("Invalid transfer date format."));
            _mockTransferService.Verify(s => s.TransferTransactionsAsync(It.IsAny<TransferRequest>()), Times.Never);
        }

        [Test]
        public async Task ExecuteTransfer_ValidTransferDate_IsPassedToTheService()
        {
            TransferRequest? sent = null;
            _mockTransferService
                .Setup(s => s.TransferTransactionsAsync(It.IsAny<TransferRequest>()))
                .Callback<TransferRequest>(r => sent = r)
                .ReturnsAsync(new TransferResult { Success = true, Message = "ok" });

            await _controller.ExecuteTransfer(new TransferRequestDto
            {
                FromAccountId = 1, ToAccountId = 2, Amount = 10m, TransferDate = "2026-11-03T10:00:00+08:00"
            });

            Assert.That(sent!.TransferDate, Is.EqualTo(new DateTimeOffset(2026, 11, 3, 10, 0, 0, TimeSpan.FromHours(8))));
        }
}
}