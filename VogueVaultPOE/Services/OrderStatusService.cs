using VogueVaultPOE.Data;
using VogueVaultPOE.Models;

namespace VogueVaultPOE.Services
{
    public class OrderStatusService
    {
        private readonly ApplicationDbContext _context;

        public OrderStatusService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<string> GetStatusForOrderAsync(string orderId)
        {
            var status = await _context.OrderStatuses.FindAsync(orderId);
            return status?.Status;
        }

        public async Task UpdateStatusAsync(string orderId, string newStatus)
        {
            var existing = await _context.OrderStatuses.FindAsync(orderId);
            if (existing != null)
            {
                existing.Status = newStatus;
                _context.Update(existing);
            }
            else
            {
                _context.OrderStatuses.Add(new OrderStatus { OrderId = orderId, Status = newStatus });
            }
            await _context.SaveChangesAsync();
        }
    }
}