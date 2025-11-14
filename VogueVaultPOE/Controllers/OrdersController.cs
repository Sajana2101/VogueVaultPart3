using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VogueVaultPOE.Models;
using VogueVaultPOE.Data;
using VogueVaultPOE.Services;
using VogueVaultSharedLibrary.Models;

namespace VogueVaultPOE.Controllers
{
    public class OrdersController : Controller
    {
        private readonly TableService _tableService;
        private readonly ILogger<OrdersController> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly OrderStatusService _statusService;

        public OrdersController(
            TableService tableService,
            ILogger<OrdersController> logger,
            UserManager<ApplicationUser> userManager,
            OrderStatusService statusService)
        {
            _tableService = tableService;
            _logger = logger;
            _userManager = userManager;
            _statusService = statusService;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var orders = (await _tableService.GetOrdersAsync()).ToList();
                var customers = await _tableService.GetCustomersAsync();
                var products = await _tableService.GetProductsAsync();

                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Unauthorized();

                var isAdmin = await IsCurrentUserAdmin();

                var currentCustomer = customers.FirstOrDefault(c => string.Equals(c.Email, user.Email, StringComparison.OrdinalIgnoreCase));
                var currentCustomerId = currentCustomer?.RowKey;

                if (!isAdmin)
                {
                    orders = orders.Where(o => o.CustomerId == currentCustomerId).ToList();
                }

                foreach (var order in orders)
                {
                    var customer = customers.FirstOrDefault(c => c.RowKey == order.CustomerId);
                    var product = products.FirstOrDefault(p => p.RowKey == (order.ProductId ?? ""));

                    order.CustomerName = customer?.Name ?? "Unknown";
                    order.ProductName = product?.Name ?? "Unknown";
                    order.Status = await _statusService.GetStatusForOrderAsync(order.RowKey) ?? "Pending";
                }

                return View(orders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching orders for Index");
                return View("Error");
            }
        }

        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            try
            {
                var order = await _tableService.GetOrderByIdAsync(id);
                if (order == null) return NotFound();

                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Unauthorized();

                var isAdmin = await IsCurrentUserAdmin();

                var customers = await _tableService.GetCustomersAsync();
                var currentCustomer = customers.FirstOrDefault(c => string.Equals(c.Email, user.Email, StringComparison.OrdinalIgnoreCase));
                var currentCustomerId = currentCustomer?.RowKey;

                if (!isAdmin && order.CustomerId != currentCustomerId)
                    return Unauthorized();

                var products = await _tableService.GetProductsAsync();
                var product = products.FirstOrDefault(p => p.RowKey == (order.ProductId ?? ""));

                order.CustomerName = customers.FirstOrDefault(c => c.RowKey == order.CustomerId)?.Name ?? "Unknown";
                order.ProductName = product?.Name ?? "Unknown";
                order.Status = await _statusService.GetStatusForOrderAsync(order.RowKey) ?? "Pending";

                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching order {OrderId} for Details", id);
                return View("Error");
            }
        }

        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            try
            {
                var order = await _tableService.GetOrderByIdAsync(id);
                if (order == null) return NotFound();

                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Unauthorized();

                var isAdmin = await IsCurrentUserAdmin();

                var customers = await _tableService.GetCustomersAsync();
                var currentCustomer = customers.FirstOrDefault(c => string.Equals(c.Email, user.Email, StringComparison.OrdinalIgnoreCase));
                var currentCustomerId = currentCustomer?.RowKey;

                if (!isAdmin && order.CustomerId != currentCustomerId)
                    return Unauthorized();

                var products = await _tableService.GetProductsAsync();
                var product = products.FirstOrDefault(p => p.RowKey == (order.ProductId ?? ""));

                order.CustomerName = customers.FirstOrDefault(c => c.RowKey == order.CustomerId)?.Name ?? "Unknown";
                order.ProductName = product?.Name ?? "Unknown";
                order.Status = await _statusService.GetStatusForOrderAsync(order.RowKey) ?? "Pending";

                return View(order);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete confirmation for order {OrderId}", id);
                return View("Error");
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            try
            {
                var order = await _tableService.GetOrderByIdAsync(id);
                if (order == null) return NotFound();

                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Unauthorized();

                var isAdmin = await IsCurrentUserAdmin();

                var customers = await _tableService.GetCustomersAsync();
                var currentCustomer = customers.FirstOrDefault(c => string.Equals(c.Email, user.Email, StringComparison.OrdinalIgnoreCase));
                var currentCustomerId = currentCustomer?.RowKey;

                if (!isAdmin && order.CustomerId != currentCustomerId)
                    return Unauthorized();

                var status = await _statusService.GetStatusForOrderAsync(order.RowKey) ?? "Pending";
                if (!isAdmin && !string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Error"] = "Only pending orders can be deleted.";
                    return RedirectToAction(nameof(Index));
                }

                await _tableService.DeleteOrderAsync(id);

                TempData["Message"] = "Order deleted successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting order {OrderId}", id);
                TempData["Error"] = "An error occurred while deleting the order.";
                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var order = await _tableService.GetOrderByIdAsync(id);
            if (order == null) return NotFound();

            order.Status = await _statusService.GetStatusForOrderAsync(order.RowKey) ?? "Pending";

            var customers = await _tableService.GetCustomersAsync();
            var products = await _tableService.GetProductsAsync();

            ViewBag.CustomerList = customers.Select(c => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = c.RowKey,
                Text = c.Name
            });

            ViewBag.ProductList = products.Select(p => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = p.RowKey,
                Text = p.Name
            });

            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(OrderEntity model)
        {
            if (!ModelState.IsValid)
            {
                var customers = await _tableService.GetCustomersAsync();
                var products = await _tableService.GetProductsAsync();

                ViewBag.CustomerList = customers.Select(c => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = c.RowKey,
                    Text = c.Name
                });

                ViewBag.ProductList = products.Select(p => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = p.RowKey,
                    Text = p.Name
                });

                return View(model);
            }

            var order = await _tableService.GetOrderByIdAsync(model.RowKey);
            if (order == null) return NotFound();

            order.CustomerId = model.CustomerId;
            order.ProductId = model.ProductId;
            await _tableService.UpdateOrderAsync(order);

            await _statusService.UpdateStatusAsync(order.RowKey, model.Status);

            TempData["Message"] = "Order updated successfully!";
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(string orderId, string newStatus)
        {
            if (!await IsCurrentUserAdmin()) return Unauthorized();
            if (string.IsNullOrEmpty(orderId) || string.IsNullOrEmpty(newStatus))
                return BadRequest();

            await _statusService.UpdateStatusAsync(orderId, newStatus);
            TempData["Message"] = "Order status updated successfully!";
            return RedirectToAction("Index");
        }

        private async Task<bool> IsCurrentUserAdmin()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return false;

            var roles = await _userManager.GetRolesAsync(user);
            return roles.Contains("Admin");
        }
    }
}
