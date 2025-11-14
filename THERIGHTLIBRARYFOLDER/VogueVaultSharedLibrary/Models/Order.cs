
using Azure;
using Azure.Data.Tables;

namespace VogueVaultSharedLibrary.Models
{
    public class OrderEntity : ITableEntity
    {

        public string PartitionKey { get; set; } = string.Empty;
        public string RowKey { get; set; } = string.Empty;
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }

        public string CustomerId { get; set; } = string.Empty;
        public string ProductId { get; set; } = string.Empty;

        public string CustomerName { get; set; } = string.Empty; 
        public string ProductName { get; set; } = string.Empty;  

        public DateTime OrderDateUtc { get; set; } = DateTime.UtcNow;
        public double Total { get; set; }

        public string Status { get; set; } 

    }
}

