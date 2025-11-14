using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace PRM392_SalesApp_Services.DTOs
{
    public class PayosWebhookRequest
    {
        [JsonPropertyName("code")]
        public string Code { get; set; }

        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("data")]
        public PayosWebhookData Data { get; set; }
    }

    public class PayosWebhookData
    {
        [JsonPropertyName("orderCode")]
        public long OrderCode { get; set; } // Đây là OrderID của chúng ta

        [JsonPropertyName("status")]
        public string Status { get; set; } // "PAID", "CANCELLED",...

        // Thêm các trường khác nếu cần
        [JsonPropertyName("amount")]
        public decimal Amount { get; set; }
    }
}
