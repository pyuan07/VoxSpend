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
    public class SimplifiedTransferControllerTests
    {
        private Mock<ITransferService> _mockTransferService;
        private Mock<ILogger<TransferController>> _mockLogger;
        private TransferController _controller;
        private readonly Guid _testUserId = Guid.NewGuid();

        [SetUp]
        public void Setup()
        {
            _mockTransferService = new Mock<ITransferService>();
            _mockLogger = new Mock<ILogger<TransferController>>();
            
            _controller = new TransferController(_mockTransferService.Object, _mockLogger.Object);
            
            // Setup user context for authorization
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
            Assert.IsInstanceOf<OkObjectResult>(result.Result);
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)okResult.Value!;
            
            Assert.IsTrue(response.Success);
            Assert.AreEqual(expectedResult.Message, response.Data!.Message);
            Assert.AreEqual(expectedResult.BalanceTransferred, response.Data.BalanceTransferred);
            Assert.AreEqual(expectedResult.ConvertedBalance, response.Data.ConvertedBalance);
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
            Assert.IsInstanceOf<OkObjectResult>(result.Result);
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)okResult.Value!;
            
            Assert.IsTrue(response.Success);
            Assert.AreEqual(expectedResult.ExchangeRateUsed, response.Data!.ExchangeRateUsed);
            
            // Verify the internal request has the correct exchange rate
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
            Assert.IsInstanceOf<BadRequestObjectResult>(result.Result);
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)badResult.Value!;
            
            Assert.IsFalse(response.Success);
            Assert.AreEqual("Transfer amount must be greater than zero", response.Message);
            
            // Verify service was not called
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
            Assert.IsInstanceOf<BadRequestObjectResult>(result.Result);
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)badResult.Value!;
            
            Assert.IsFalse(response.Success);
            Assert.AreEqual("Transfer amount must be greater than zero", response.Message);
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
            Assert.IsInstanceOf<BadRequestObjectResult>(result.Result);
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)badResult.Value!;
            
            Assert.IsFalse(response.Success);
            Assert.AreEqual("Cannot transfer to the same account", response.Message);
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
            Assert.IsInstanceOf<BadRequestObjectResult>(result.Result);
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)badResult.Value!;
            
            Assert.IsFalse(response.Success);
            Assert.AreEqual(failureResult.Message, response.Message);
            Assert.IsFalse(response.Data!.Success);
            Assert.AreEqual(failureResult.Message, response.Data.Message);
        }

        [Test]
        public async Task ExecuteTransfer_ServiceThrowsException_ReturnsBadRequest()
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
            Assert.IsInstanceOf<BadRequestObjectResult>(result.Result);
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<TransferResult>)badResult.Value!;
            
            Assert.IsFalse(response.Success);
            Assert.AreEqual("Failed to execute transfer", response.Message);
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

            // Assert - Verify the mapping to internal TransferRequest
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
            Assert.IsInstanceOf<OkObjectResult>(result.Result);
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<IReadOnlyList<TransferSummary>>)okResult.Value!;
            
            Assert.IsTrue(response.Success);
            Assert.AreEqual(expectedHistory.Count, response.Data!.Count);
            Assert.AreEqual(expectedHistory[0].TransferPairId, response.Data[0].TransferPairId);
            Assert.IsTrue(response.Message!.Contains($"{expectedHistory.Count} transfer records"));
        }

        [Test]
        public async Task GetTransferHistory_ServiceThrowsException_ReturnsBadRequest()
        {
            // Arrange
            _mockTransferService
                .Setup(s => s.GetTransferHistoryAsync(_testUserId))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _controller.GetTransferHistory();

            // Assert
            Assert.IsInstanceOf<BadRequestObjectResult>(result.Result);
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<IReadOnlyList<TransferSummary>>)badResult.Value!;
            
            Assert.IsFalse(response.Success);
            Assert.AreEqual("Failed to get transfer history", response.Message);
        }
    }
}