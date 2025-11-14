
using Azure;
using Azure.Data.Tables;
using System.ComponentModel.DataAnnotations;

namespace VogueVaultSharedLibrary.Models
{
    public class ProductEntity : ITableEntity
    {
        public string PartitionKey { get; set; } = "Product";
        public string RowKey { get; set; } = Guid.NewGuid().ToString("n");
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }


        public string Name { get; set; } = string.Empty;
        public double Price { get; set; }

        [Display(Name = "Image")]
        public string ImageBlobUrl { get; set; } = string.Empty; // blob SAS or public URL

    }
}
