using System.Diagnostics.CodeAnalysis;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using E_CommerceApplication.Domain.Entities;
using E_CommerceApplication.Domain.Enumerations;
using E_CommerceApplication.Infrastructure.CachingInfrastructure;
using E_CommerceApplication.Infrastructure.Models;
using E_CommerceApplication.Infrastructure.Options;
using E_CommerceApplication.Infrastructure.PaystackInfrastructure.Interface;
using E_CommerceApplication.Infrastructure.Repositories.Interface;
using E_CommerceApplication.Infrastructure.Responses;
using E_CommerceApplication.Infrastructure.ServiceBusInfrastructure.Publisher;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SharedKernel.Extensions;

namespace E_CommerceApplication.Infrastructure.PaystackInfrastructure.Implementation;

[SuppressMessage("ReSharper", "NullableWarningSuppressionIsUsed")]
[SuppressMessage("Performance", "CA1873:Avoid potentially expensive logging")]
[SuppressMessage("Performance", "CA1869:Cache and reuse \'JsonSerializerOptions\' instances")]
public class PaystackService : IPaystackService
{
    private readonly PaystackSettings _paystackSettings;

    private readonly ServiceBusSettings _serviceBusSettings;

    private readonly HttpClient _httpClient;

    private readonly IUserRepository _userRepository;

    private readonly ICartRepository _cartRepository;

    private readonly IUnitOfWork _unitOfWork;

    private readonly IPaymentRepository _paymentRepository;

    private readonly ILogger<PaystackService> _logger;

    private readonly IHybridCachingService _hybridCachingService;

    private readonly IServiceBusPublisher _serviceBusPublisher;

    public PaystackService(IOptions<ServiceBusSettings> serviceBusOptions,
        IOptions<PaystackSettings> paystackOptions,
        HttpClient httpClient,
        IUserRepository userRepository,
        ICartRepository cartRepository,
        IUnitOfWork unitOfWork,
        IPaymentRepository paymentRepository,
        ILogger<PaystackService> logger,
        IHybridCachingService hybridCachingService,
        IServiceBusPublisher serviceBusPublisher)
    {
        _paystackSettings = paystackOptions.Value ?? throw new ArgumentNullException(nameof(paystackOptions));

        _serviceBusSettings = serviceBusOptions.Value ?? throw new ArgumentNullException(nameof(serviceBusOptions));

        _httpClient = httpClient;

        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        _userRepository = userRepository;

        _cartRepository = cartRepository;

        _unitOfWork = unitOfWork;

        _paymentRepository = paymentRepository;

        _logger = logger;

        _hybridCachingService = hybridCachingService;

        _serviceBusPublisher = serviceBusPublisher;
    }

    public async Task ProcessPayment(PaymentDetails paymentDetails)
    {
        await using var transaction = await _unitOfWork.BeginTransaction();

        try
        {
            var user = await _userRepository.GetByIdAsync(paymentDetails.UserId);

            if (user == null)
            {
                _logger.LogInformation("User with email not found ");

                return;
            }

            var cart = await _cartRepository.GetCartAndCartItemsAndProductByUserId(user.Id);

            if (cart is null)
            {
                _logger.LogInformation("User cart not found");

                return;
            }

            var order = user.Orders.FirstOrDefault(x => x.Id == paymentDetails.OrderId);

            if (order is null)
            {
                _logger.LogInformation("User order not found");

                return;
            }

            order.SetPaidAt(DateTime.UtcNow.AddHours(1));

            var payment = Payment.CreateNewPayment(paymentDetails.UserId, paymentDetails.OrderId, paymentDetails.Email,
                paymentDetails.Amount);

            var callBackUrl = $"http://localhost:5171/api/payment/callback?paymentId={payment.Id}";

            var initializePaymentResult =
                await InitializePaymentWithPaystackAsync(paymentDetails.Amount, paymentDetails.Email, callBackUrl);

            if (!initializePaymentResult.IsSuccess)
            {
                _logger.LogError("Initialize payment failed {}", initializePaymentResult.Error);

                await SaveAndUpdateEntitiesAfterPaymentInitialization(user, payment, order, false);

                await transaction.CommitAsync();

                await SendEmailAfterPaymentInitializationFromPaystack(false, user, order);

                await InvalidatePaymentCache(user);

                return;
            }

            var paymentUrl = initializePaymentResult.Value!.data.authorization_url;

            var paymentReference = initializePaymentResult.Value!.data.reference;

            _logger.LogInformation("This is the payment reference and payment url {paymentReference} {paymentUrl}",
                paymentReference, paymentUrl);

            payment.SetPaystackReference(paymentReference);

            await SaveAndUpdateEntitiesAfterPaymentInitialization(user, payment, order, true, paymentReference);

            await transaction.CommitAsync();

            await SendEmailAfterPaymentInitializationFromPaystack(true, user, order, paymentUrl);

            await InvalidatePaymentCache(user);
        }
        catch
        {
            _logger.LogError("Transaction was rolled back for initializing payment.");

            await transaction.RollbackAsync();
        }
    }

    public async Task<OperationResult<string>> PaymentVerification(Guid id)
    {
        await using var transaction = await _unitOfWork.BeginTransaction();

        try
        {
            var payment = await _paymentRepository.GetPaymentByIdAsync(id);

            if (payment is null)
                return OperationResult<string>.Failure("Payment could not be found.");

            if (payment.PaymentStatus == PaymentStatus.Success)
                return OperationResult<string>.Failure("Payment has already completed.");

            var order = payment.Order!;

            var user = payment.User!;

            var paymentVerificationResult = await VerifyTransactionWithPaystackAsync(payment.PaystackReference);

            if (!paymentVerificationResult.IsSuccess)
            {
                _logger.LogError("Verifying payment failed {}", paymentVerificationResult.Error);

                await UpdateEntitiesAfterPaymentVerificationFromPaystack(false, payment, order);

                await transaction.CommitAsync();

                await SendEmailAfterPaymentVerificationFromPaystack(user, order, payment);

                return OperationResult<string>.Failure("Payment failed.");
            }

            var jsonNode = paymentVerificationResult.Value!;

            var transactionStatus = jsonNode["data"]?["status"]?.GetValue<string>()!;

            if (!transactionStatus.Equals("success", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogError("Transaction failed this is the status from paystack {}", transactionStatus);

                await UpdateEntitiesAfterPaymentVerificationFromPaystack(false, payment, order);

                await transaction.CommitAsync();

                await SendEmailAfterPaymentVerificationFromPaystack(user, order, payment);

                return OperationResult<string>.Failure("Payment failed.");
            }

            _logger.LogInformation("Verification succeeded.");

            await UpdateEntitiesAfterPaymentVerificationFromPaystack(false, payment, order);

            await transaction.CommitAsync();

            await SendEmailAfterPaymentVerificationFromPaystack(user, order, payment);

            return OperationResult<string>.Success("Payment was successful.");
        }
        catch (Exception ex)
        {
            _logger.LogInformation(ex, "An error occurred here {}", ex.Message);

            await transaction.RollbackAsync();

            return OperationResult<string>.Failure("Payment failed");
        }
    }

    private async Task<OperationResult<PaystackResponse>> InitializePaymentWithPaystackAsync(decimal amount,
        string email,
        string callbackUrl)
    {
        try
        {
            var amountInKobo = ((int)(amount * 100)).ToString();

            var url = $"{_paystackSettings.BaseUrl}{_paystackSettings.InitializeUrl}";

            var paystackRequest = new PaystackRequest
            {
                Amount = amountInKobo,
                Email = email,
                callback_url = callbackUrl
            };

            var json = JsonSerializer.Serialize(paystackRequest, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, url)
            {
                Content = new StringContent(json, Encoding.UTF8,
                    "application/json"),
                Headers = { Authorization = new AuthenticationHeaderValue("Bearer", _paystackSettings.SecretKey) }
            };

            var response = await _httpClient.SendAsync(httpRequestMessage);

            var data = await response.Content.ReadAsStringAsync();

            _logger.LogInformation("This is the paystack response {}", data);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogInformation("This is the response code {}", response.StatusCode.ToString());

                return OperationResult<PaystackResponse>.Failure("An error occurred");
            }

            var result = JsonSerializer.Deserialize<PaystackResponse>(data);

            return result is not null
                ? OperationResult<PaystackResponse>.Success(result)
                : OperationResult<PaystackResponse>.Failure(
                    "An unexpected error occurred. Initialization response is null");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred.");

            return OperationResult<PaystackResponse>.Failure("An unexpected error occurred initializing payment.");
        }
    }

    private async Task<OperationResult<JsonNode>> VerifyTransactionWithPaystackAsync(string reference)
    {
        try
        {
            var url = $"{_paystackSettings.BaseUrl}{_paystackSettings.VerificationUrl}{reference}";

            _logger.LogInformation("this is the paystack key {}", _paystackSettings.SecretKey);

            HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, url)
            {
                Headers = { Authorization = new AuthenticationHeaderValue("Bearer", _paystackSettings.SecretKey) }
            };

            var response = await _httpClient.SendAsync(httpRequestMessage);

            if (!response.IsSuccessStatusCode)
                return OperationResult<JsonNode>.Failure("An unexpected error occurred. Response was unsuccessful");

            var json = await response.Content.ReadAsStringAsync();

            _logger.LogInformation("This is the json node response as string {}", json);

            if (string.IsNullOrEmpty(json))
                return OperationResult<JsonNode>.Failure("Content is null");

            var jsonNode = JsonNode.Parse(json);

            return jsonNode is null
                ? OperationResult<JsonNode>.Failure("Json node is null")
                : OperationResult<JsonNode>.Success(jsonNode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred calling the verify payment method");

            return OperationResult<JsonNode>.Failure("An unexpected error occurred");
        }
    }

    private async Task SaveAndUpdateEntitiesAfterPaymentInitialization(User user, Payment payment, Order order,
        bool isPaymentInitializationSuccessful, string paymentReference = "")
    {
        if (!isPaymentInitializationSuccessful)
        {
            payment.SetPaymentStatus(PaymentStatus.Failure);

            order.SetOrderStatus(OrderStatus.Failure);
        }
        else
        {
            payment.SetPaystackReference(paymentReference);
        }

        await _paymentRepository.InsertPaymentAsync(payment);

        user.Payments.Add(payment);

        var isSaved = await _unitOfWork.SaveChangesAsync();

        if (!isSaved)
        {
            _logger.LogError("Failed to save payment {PaymentId} for user {UserId}", payment.Id, user.Id);
        }
    }

    private async Task UpdateEntitiesAfterPaymentVerificationFromPaystack(bool isPaymentVerificationSuccessful,
        Payment payment, Order order)
    {
        payment.SetModifiedOn(DateTime.UtcNow.AddHours(1));

        if (!isPaymentVerificationSuccessful)
        {
            payment.SetPaymentStatus(PaymentStatus.Failure);

            order.SetOrderStatus(OrderStatus.Failure);
        }
        else
        {
            payment.SetPaymentStatus(PaymentStatus.Success);

            order.SetOrderStatus(OrderStatus.Success);

            var unClearedCartItems = order.CartItems.Where(x => x.CartStatus == CartStatus.Uncleared);

            foreach (var cartItem in unClearedCartItems)
            {
                _logger.LogInformation("I started calculating stock from here ");

                await CalculateStockForProducts(cartItem);

                cartItem.SetCartStatus(CartStatus.Cleared);
            }
        }

        var isUpdated = await _unitOfWork.SaveChangesAsync();

        if (!isUpdated)
        {
            _logger.LogInformation("Unable to update payment after verification");
        }
    }

    private async Task CalculateStockForProducts(CartItem cartItem)
    {
        var product = cartItem.Product!;

        var productQuantity = product.Quantity;

        var quantityOfItemInCart = cartItem.Quantity;

        var remainingQuantity = productQuantity - quantityOfItemInCart;

        if (remainingQuantity <= 0)
        {
            var admin = await _userRepository.GetAdmin(Roles.Admin);

            var emailBody = AppExtensions.LowStockAlertMailBody(admin.FirstName, product.Name, product.Id.ToString(),
                remainingQuantity);

            var emailDetails = new EmailDetails
            {
                Body = emailBody,
                RecipientEmail = admin.Email,
                Subject = "URGENT RESTOCK PRODUCT"
            };

            await _serviceBusPublisher.PushToServiceBusQueueAsync(emailDetails, _serviceBusSettings.EmailQueueName);
        }

        product.SetQuantity(remainingQuantity);
    }

    private async Task SendEmailAfterPaymentVerificationFromPaystack(User user, Order order, Payment payment)
    {
        var emailBody = AppExtensions.PaymentStatusMailBody(user.FirstName, order.Id.ToString(), payment.PaymentStatus);

        var emailDetails = new EmailDetails
        {
            Body = emailBody,
            RecipientEmail = user.Email,
            Subject = "ORDER STATUS"
        };

        await _serviceBusPublisher.PushToServiceBusQueueAsync(emailDetails, _serviceBusSettings.EmailQueueName);
    }

    private async Task SendEmailAfterPaymentInitializationFromPaystack(bool isPaymentInitializationSuccessful,
        User user,
        Order order, string paymentUrl = "")
    {
        var mailBody = isPaymentInitializationSuccessful
            ? AppExtensions.CompletePaymentMailBody(user.FirstName, order.Id.ToString(), paymentUrl)
            : AppExtensions.PaymentStatusMailBody(user.FirstName, order.Id.ToString(), PaymentStatus.Failure);

        var emailDetails = new EmailDetails
        {
            Body = mailBody,
            RecipientEmail = user.Email,
            Subject = isPaymentInitializationSuccessful ? "COMPLETE PAYMENT" : "ORDER STATUS"
        };

        await _serviceBusPublisher.PushToServiceBusQueueAsync(emailDetails, _serviceBusSettings.EmailQueueName);
    }

    private async Task InvalidatePaymentCache(User user)
    {
        var tag = $"{AppExtensions.UserPaymentTag}{user.Id}";

        await _hybridCachingService.RemoveByTagAsync([tag]);
    }
}