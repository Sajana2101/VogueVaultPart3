using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VogueVaultPOE.Data;
using VogueVaultPOE.Models;
using VogueVaultPOE.Services;
using VogueVaultSharedLibrary.Models;

namespace VogueVaultPOE.Controllers
{
    [Authorize(Roles = "Customer,Admin")]
    public class CartController : Controller
    {
        private readonly TableService _tableService;
        private readonly UserManager<ApplicationUser> _userManager;
        private const string SessionKey = "Cart";

        public CartController(TableService tableService, UserManager<ApplicationUser> userManager)
        {
            _tableService = tableService;
            _userManager = userManager;
        }

        public IActionResult Index()
        {
            var cart = HttpContext.Session.GetObject<List<CartItem>>(SessionKey) ?? new List<CartItem>();
            return View(cart);
        }

        [HttpPost]
        public IActionResult AddToCart(string productId, string productName, decimal price, string imageUrl)
        {
            var cart = HttpContext.Session.GetObject<List<CartItem>>(SessionKey) ?? new List<CartItem>();

            var existing = cart.FirstOrDefault(c => c.ProductId == productId);
            if (existing != null)
                existing.Quantity++;
            else
                cart.Add(new CartItem
                {
                    ProductId = productId,
                    ProductName = productName,
                    Price = price,
                    ImageUrl = imageUrl,
                    Quantity = 1
                });

            HttpContext.Session.SetObject(SessionKey, cart);
            return Ok();
        }

        public IActionResult Remove(string id)
        {
            var cart = HttpContext.Session.GetObject<List<CartItem>>(SessionKey) ?? new List<CartItem>();
            var item = cart.FirstOrDefault(c => c.ProductId == id);

            if (item != null)
                cart.Remove(item);

            HttpContext.Session.SetObject(SessionKey, cart);
            return RedirectToAction("Index");
        }

        public IActionResult Clear()
        {
            HttpContext.Session.Remove(SessionKey);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Checkout()
        {
            var cart = HttpContext.Session.GetObject<List<CartItem>>(SessionKey) ?? new List<CartItem>();
            if (!cart.Any())
                return RedirectToAction("Index");

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var allCustomers = await _tableService.GetCustomersAsync();

            var customer = allCustomers.FirstOrDefault(c => c.RowKey == user.Id.ToString() || c.Email == user.Email);
            if (customer == null)
            {
                customer = new CustomerEntity
                {
                    PartitionKey = "CUSTOMER",
                    RowKey = Guid.NewGuid().ToString("n"),
                    Name = user.FullName ?? user.UserName,
                    Email = user.Email
                };
                await _tableService.CreateCustomerAsync(customer);
            }

            foreach (var item in cart)
            {
                var order = new OrderEntity
                {
                    PartitionKey = "ORDER",
                    RowKey = Guid.NewGuid().ToString("n"),
                    CustomerId = customer.RowKey,
                    ProductId = item.ProductId,
                    OrderDateUtc = DateTime.UtcNow
                };

                await _tableService.CreateOrderAsync(order);
                await _tableService.EnqueueOrderAsync(order);
            }

            HttpContext.Session.Remove(SessionKey);
            TempData["Message"] = "Your order has been placed successfully!";
            return RedirectToAction("Index", "Orders");
        }
    }
}
