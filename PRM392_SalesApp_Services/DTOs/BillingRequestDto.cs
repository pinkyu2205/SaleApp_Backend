using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace PRM392_SalesApp_Services.DTOs
{
    public class BillingRequestDto
    {
        [Required]
        public string PaymentMethod { get; set; }

        [Required]
        [MaxLength(255)]
        public string BillingAddress { get; set; }
    }
}
