using E_CommerceApplication.Domain.Enumerations;

namespace SharedKernel.Extensions;

public static class AppExtensions
{
    public const string UserPaymentTag = "user:payment:tag";

    public static string RegistrationCompleteMailBody(string firstname)
    {
        return $"""
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset="UTF-8">
                    <title>Welcome</title>
                </head>
                <body style="font-family: Arial, sans-serif; padding: 20px; background-color: #f5f5f5;">
                    <div style="max-width: 600px; margin: 0 auto; background-color: white; padding: 30px; border-radius: 5px;">
                        <h2 style="color: #4CAF50;">Welcome to Our Store!</h2>
                        
                        <p>Hi <strong>{firstname}</strong>,</p>
                        
                        <p>Thank you for registering with us! Your account has been successfully created.</p>
                        
                        <p>You can now start shopping and enjoy our products and exclusive deals.</p>
                        
                        <p style="margin-top: 30px;">
                            <a href="#" style="background-color: #4CAF50; color: white; padding: 12px 30px; text-decoration: none; border-radius: 4px; display: inline-block;">Start Shopping</a>
                        </p>
                        
                        <p style="margin-top: 30px;">Happy Shopping!<br>The Team</p>
                        
                        <hr style="margin-top: 40px; border: none; border-top: 1px solid #ddd;">
                        
                        <p style="font-size: 12px; color: #666; text-align: center;">© 2025 SafeTransac. All rights reserved.</p>
                    </div>
                </body>
                </html>
                """;
    }

    public static string PaymentStatusMailBody(string firstname, string orderId, PaymentStatus paymentStatus)
    {
        var isSuccess = paymentStatus == PaymentStatus.Success;

        var statusColor = isSuccess ? "#4CAF50" : "#f44336";

        var statusText = isSuccess ? "Payment Successful" : "Payment Failed";

        var messageText = isSuccess
            ? "Your payment has been successfully processed. Your order is being prepared for shipment."
            : "Unfortunately, your payment could not be processed. Please try again or use a different payment method.";

        var buttonText = isSuccess ? "View Order Details" : "Retry Payment";

        var buttonColor = isSuccess ? "#4CAF50" : "#f44336";

        return $"""
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset="UTF-8">
                    <title>Payment Status</title>
                </head>
                <body style="font-family: Arial, sans-serif; padding: 20px; background-color: #f5f5f5;">
                    <div style="max-width: 600px; margin: 0 auto; background-color: white; padding: 30px; border-radius: 5px;">
                        <h2 style="color: {statusColor};">{statusText}</h2>
                        
                        <p>Hi <strong>{firstname}</strong>,</p>
                        
                        <p>{messageText}</p>
                        
                        <div style="background-color: #f9f9f9; padding: 20px; border-radius: 4px; margin: 20px 0;">
                            <p style="margin: 5px 0;"><strong>Order ID:</strong> {orderId}</p>
                            <p style="margin: 5px 0;"><strong>Payment Status:</strong> <span style="color: {statusColor}; font-weight: bold;">{statusText}</span></p>
                        </div>
                        
                        <p style="margin-top: 30px;">
                            <a href="#" style="background-color: {buttonColor}; color: white; padding: 12px 30px; text-decoration: none; border-radius: 4px; display: inline-block;">{buttonText}</a>
                        </p>
                        
                        <p style="margin-top: 30px;">
                            {(isSuccess ? "Thank you for shopping with us!<br>The Team" : "If you need assistance, please contact our support team.<br>The Team")}
                        </p>
                        
                        <hr style="margin-top: 40px; border: none; border-top: 1px solid #ddd;">
                        
                        <p style="font-size: 12px; color: #666; text-align: center;">© 2025 SafeTransac. All rights reserved.</p>
                    </div>
                </body>
                </html>
                """;
    }

    public static string LowStockAlertMailBody(string adminName, string productName, string productId,
        int currentStock = 0)
    {
        return $"""
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset="UTF-8">
                    <title>Low Stock Alert</title>
                </head>
                <body style="font-family: Arial, sans-serif; padding: 20px; background-color: #f5f5f5;">
                    <div style="max-width: 600px; margin: 0 auto; background-color: white; padding: 30px; border-radius: 5px;">
                        <h2 style="color: #ff9800;">Low Stock Alert</h2>
                        
                        <p>Hi <strong>{adminName}</strong>,</p>
                        
                        <p>This is to inform you that the following product is out of stock and needs to be restocked urgently.</p>
                        
                        <div style="background-color: #fff3cd; padding: 20px; border-left: 4px solid #ff9800; border-radius: 4px; margin: 20px 0;">
                            <p style="margin: 5px 0;"><strong>Product Name:</strong> {productName}</p>
                            <p style="margin: 5px 0;"><strong>Product ID:</strong> {productId}</p>
                            <p style="margin: 5px 0;"><strong>Current Stock:</strong> <span style="color: #d32f2f; font-weight: bold;">{currentStock} units</span></p>
                        </div>
                        
                        <p>Please take immediate action to restock this product to avoid losing potential sales.</p>
                        
                        <p style="margin-top: 30px;">
                            <a href="#" style="background-color: #ff9800; color: white; padding: 12px 30px; text-decoration: none; border-radius: 4px; display: inline-block;">Manage Inventory</a>
                        </p>
                        
                        <p style="margin-top: 30px;">Best regards,<br>SafeTransac System</p>
                        
                        <hr style="margin-top: 40px; border: none; border-top: 1px solid #ddd;">
                        
                        <p style="font-size: 12px; color: #666; text-align: center;">© 2025 SafeTransac. All rights reserved.</p>
                    </div>
                </body>
                </html>
                """;
    }

    public static string CompletePaymentMailBody(string firstname, string orderId, string paymentUrl)
    {
        return $"""
                <!DOCTYPE html>
                <html>
                <head>
                    <meta charset="UTF-8">
                    <title>Complete Your Payment</title>
                </head>
                <body style="font-family: Arial, sans-serif; padding: 20px; background-color: #f5f5f5;">
                    <div style="max-width: 600px; margin: 0 auto; background-color: white; padding: 30px; border-radius: 5px;">
                        <h2 style="color: #2196F3;">Complete Your Payment</h2>
                        
                        <p>Hi <strong>{firstname}</strong>,</p>
                        
                        <p>Thank you for placing your order with us! Your order has been created successfully.</p>
                        
                        <p>To complete your purchase, please click the button below to proceed with payment.</p>
                        
                        <div style="background-color: #f9f9f9; padding: 20px; border-radius: 4px; margin: 20px 0;">
                            <p style="margin: 5px 0;"><strong>Order ID:</strong> {orderId}</p>
                        </div>
                        
                        <p style="margin-top: 30px; text-align: center;">
                            <a href="{paymentUrl}" style="background-color: #2196F3; color: white; padding: 15px 40px; text-decoration: none; border-radius: 4px; display: inline-block; font-weight: bold;">Complete Payment</a>
                        </p>
                        
                        <p style="margin-top: 30px; font-size: 14px; color: #666;">
                            <strong>Note:</strong> This payment link is secure and will expire in 24 hours. If you have any issues, please contact our support team.
                        </p>
                        
                        <p style="margin-top: 30px;">Thank you for shopping with us!<br>The Team</p>
                        
                        <hr style="margin-top: 40px; border: none; border-top: 1px solid #ddd;">
                        
                        <p style="font-size: 12px; color: #666; text-align: center;">© 2025 SafeTransac. All rights reserved.</p>
                    </div>
                </body>
                </html>
                """;
    }
}