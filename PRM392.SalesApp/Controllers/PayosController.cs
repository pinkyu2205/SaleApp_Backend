//// In PRM392.SalesApp/Controllers/PayosController.cs

//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.SignalR;
//using Microsoft.EntityFrameworkCore;

//// --- SỬA LỖI SDK v2 ---
//using PayOS; // 1. THÊM using này
//using PayOS.Models.V2.PaymentRequests; // 2. GIỮ NGUYÊN using này
//// 3. XÓA 2 using cũ (nếu có): PayOS.Net.Data, PayOS.Net.Services
//// -----------------------

//using PRM392.SalesApp.Repositories.Data;
//using PRM392.SalesApp.Repositories.Interfaces;
//using PRM392.SalesApp.Repositories.Models;
//using PRM392.SalesApp.Services.DTOs; // Phải có để thấy BillingRequestDto
//using PRM392.SalesApp.Services.Hubs;
//using PRM392.SalesApp.Services.Interfaces;
//using PRM392_SalesApp_Services.DTOs; // DTOs cũ
//using System.Security.Claims;

//namespace PRM392.SalesApp.API.Controllers
//{
//    [ApiController]
//    [Route("api/[controller]")]
//    public class PayosController : ControllerBase
//    {
//        private readonly IConfiguration _config;
//        private readonly ICartRepository _cartRepo;
//        private readonly SalesAppDbContext _db;
//        private readonly IHubContext<ChatHub> _chatHubContext;
//        private readonly IConnectionManager _connectionManager;

//        // --- SỬA LỖI CS0118 ---
//        // 4. Sử dụng tên đầy đủ PayOS.PayOS để tránh xung đột namespace
//        private readonly PayOS.PayOS _payOS;

//        public PayosController(
//            IConfiguration config,
//            ICartRepository cartRepo,
//            SalesAppDbContext db,
//            IHubContext<ChatHub> chatHubContext,
//            IConnectionManager connectionManager)
//        {
//            _config = config;
//            _cartRepo = cartRepo;
//            _db = db;
//            _chatHubContext = chatHubContext;
//            _connectionManager = connectionManager;

//            // 5. Sử dụng tên đầy đủ PayOS.PayOS
//            _payOS = new PayOS.PayOS(
//                _config["PayOS:ClientId"],
//                _config["PayOS:ApiKey"],
//                _config["PayOS:ChecksumKey"]
//            );
//        }

//        /// <summary>
//        /// ENDPOINT 1: App gọi để tạo và lấy URL thanh toán
//        /// </summary>
//        [HttpPost("create-payment-link")]
//        [Authorize]
//        public async Task<IActionResult> CreatePaymentLink([FromBody] BillingRequestDto billingInfo)
//        {
//            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
//            if (!int.TryParse(userIdStr, out var userId)) return Unauthorized("Invalid token.");

//            try
//            {
//                var cart = await _cartRepo.GetOpenCartByUserIdAsync(userId);
//                if (cart == null || !cart.Items.Any())
//                {
//                    return BadRequest(new { message = "Giỏ hàng rỗng" });
//                }

//                // 1. Tạo Order và Payment với trạng thái "Pending"
//                var newOrder = new Order
//                {
//                    UserID = userId,
//                    CartID = cart.CartID,
//                    OrderStatus = "Pending", // QUAN TRỌNG
//                    BillingAddress = billingInfo.BillingAddress,
//                    PaymentMethod = billingInfo.PaymentMethod,
//                    OrderDate = DateTime.UtcNow
//                };
//                await _db.Orders.AddAsync(newOrder);
//                await _db.SaveChangesAsync(); // Lưu để lấy OrderID

//                var newPayment = new Payment
//                {
//                    OrderID = newOrder.OrderID,
//                    Amount = cart.TotalPrice,
//                    PaymentStatus = "Pending",
//                    PaymentDate = DateTime.UtcNow
//                };
//                await _db.Payments.AddAsync(newPayment);
//                await _db.SaveChangesAsync();

//                // 2. Lấy URL Ngrok từ appsettings.json
//                string ngrokUrl = _config["Ngrok:PublicUrl"];
//                if (string.IsNullOrEmpty(ngrokUrl))
//                {
//                    throw new Exception("Chưa cấu hình Ngrok:PublicUrl");
//                }

//                string returnUrl = ngrokUrl + "/api/payos/payment-return"; // Nơi redirect user
//                string cancelUrl = ngrokUrl + "/api/payos/payment-return?success=false"; // Nơi redirect user

//                // --- SỬA LỖI CS0246 ---
//                // 6. Sử dụng 'CreatePaymentLinkRequest' (v2) thay vì 'PaymentData' (v1)
//                CreatePaymentLinkRequest paymentData = new CreatePaymentLinkRequest(
//                    orderCode: newOrder.OrderID, // Dùng OrderID của bạn
//                    amount: (int)cart.TotalPrice,
//                    description: "Thanh toan don hang " + newOrder.OrderID,
//                    returnUrl: returnUrl,
//                    cancelUrl: cancelUrl
//                );
//                // (Bạn có thể thêm các trường tùy chọn khác ở đây nếu muốn)
//                // paymentData.buyerName = "Ten Khach Hang"; 

//                // 7. Tạo link thanh toán
//                CreatePaymentLinkResponse response = await _payOS.createPaymentLink(paymentData);

//                // 8. Sửa lỗi thuộc tính: 'CheckoutUrl' -> 'checkoutUrl' (chữ 'c' viết thường)
//                return Ok(new { paymentUrl = response.checkoutUrl });
//            }
//            catch (Exception ex)
//            {
//                return StatusCode(500, new { message = "Lỗi khi tạo thanh toán: " + ex.Message });
//            }
//        }

//        /// <summary>
//        /// ENDPOINT 2: PayOS gọi về (Webhook)
//        /// (Code này không thay đổi, vì nó nhận DTO tùy chỉnh của chúng ta)
//        /// </summary>
//        [HttpPost("webhook")]
//        [AllowAnonymous] // Phải public!
//        public async Task<IActionResult> PayosWebhook([FromBody] PayosWebhookRequest webhookBody)
//        {
//            try
//            {
//                // (Giả sử đã verify)
//                if (webhookBody.Success && webhookBody.Data.Status == "PAID")
//                {
//                    long orderId = webhookBody.Data.OrderCode;

//                    // 2. Lấy Order, Cart, Payment từ DB
//                    var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderID == orderId);
//                    if (order == null) throw new Exception("Không tìm thấy đơn hàng");

//                    var cart = await _db.Carts.FirstOrDefaultAsync(c => c.CartID == order.CartID);
//                    var payment = await _db.Payments.FirstOrDefaultAsync(p => p.OrderID == orderId);

//                    // 3. Chỉ cập nhật nếu đơn hàng đang "Pending"
//                    if (order.OrderStatus == "Pending")
//                    {
//                        order.OrderStatus = "Success";
//                        cart.Status = "CheckedOut";
//                        payment.PaymentStatus = "Success";

//                        await _db.SaveChangesAsync();

//                        // 4. Gửi SignalR thông báo cho client (app)
//                        if (order.UserID.HasValue)
//                        {
//                            var connections = _connectionManager.GetConnections(order.UserID.Value);
//                            if (connections.Any())
//                            {
//                                await _chatHubContext.Clients.Clients(connections.ToList())
//                                    .SendAsync("PaymentSuccess", new { orderId = order.OrderID });
//                            }
//                        }
//                    }
//                }

//                // 5. Báo cho PayOS là đã nhận OK
//                return Ok(new { message = "Webhook received" });
//            }
//            catch (Exception ex)
//            {
//                // Ghi log lỗi
//                return StatusCode(500, new { message = "Webhook error: " + ex.Message });
//            }
//        }

//        /// <summary>
//        /// ENDPOINT 3: PayOS redirect người dùng về (Client Redirect)
//        /// (Code này không thay đổi)
//        /// </summary>
//        [HttpGet("payment-return")]
//        [AllowAnonymous]
//        public IActionResult PaymentReturn()
//        {
//            // Chỉ cần trả về 1 trang HTML đơn giản
//            // WebView của app sẽ phát hiện URL này và đóng lại
//            string html = @"
//                <html>
//                <head><title>Đang xử lý</title></head>
//                <body style='font-family: sans-serif; text-align: center; padding-top: 50px;'>
//                    <h1>Đang xử lý thanh toán của bạn...</h1>
//                    <p>Vui lòng chờ. Cửa sổ này sẽ tự động đóng.</p>
//                </body>
//                </html>";

//            return Content(html, "text/html");
//        }
//    }
//}