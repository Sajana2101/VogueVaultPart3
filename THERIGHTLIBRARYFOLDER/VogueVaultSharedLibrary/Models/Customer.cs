
using Azure;
using Azure.Data.Tables;
using System.ComponentModel.DataAnnotations;

namespace VogueVaultSharedLibrary.Models
{
    public class CustomerEntity : ITableEntity
    {
        //Fields for azure tables
        public string PartitionKey { get; set; } = "CUSTOMER";
        public string RowKey { get; set; } = Guid.NewGuid().ToString("n");
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }


        [Display(Name = "Full Name")]
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; } = string.Empty;
    }
}
