using System.ComponentModel.DataAnnotations;

namespace VogueVaultPOE.Models
{
    public class OrderStatus
    {
        [Key]
        public string OrderId { get; set; }   
        public string Status { get; set; }
    }
}