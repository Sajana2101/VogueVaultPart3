using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Threading.Tasks;
using VogueVaultPOE.Services;
using VogueVaultSharedLibrary.Models;

namespace VogueVaultPOE.Controllers
{
    public class ProductsController : Controller
    {
        private const string Partition = "PRODUCT";

        private readonly TableService _tableService;
        private readonly BlobService _blobService;
        private readonly ILogger<ProductsController> _logger;

        public ProductsController(TableService tableService, BlobService blobService, ILogger<ProductsController> logger)
        {
            _tableService = tableService;
            _blobService = blobService;
            _logger = logger;
        }

      
        public async Task<IActionResult> Index(string? search, double? minPrice, double? maxPrice)
        {
            var products = await _tableService.GetProductsAsync();
            foreach (var p in products)
                _logger.LogInformation("RowKey={RowKey}, Name={Name}", p.RowKey, p.Name);


            if (!string.IsNullOrWhiteSpace(search))
                products = products.FindAll(p => !string.IsNullOrEmpty(p.Name) &&
                                                 p.Name.Contains(search, StringComparison.OrdinalIgnoreCase));

            if (minPrice.HasValue)
                products = products.FindAll(p => p.Price >= minPrice.Value);

            if (maxPrice.HasValue)
                products = products.FindAll(p => p.Price <= maxPrice.Value);

            return View(products);
        }


        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            _logger.LogInformation("Details called with id={Id}", id);

            var product = await _tableService.GetProductByIdAsync(id);
            if (product == null)
            {
                _logger.LogWarning("Product not found for id={Id}", id);
                return Content($"Product not found. Did you pass the correct RowKey? Id={id}");
            }

            return View(product);
        }


        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Products = await _tableService.GetProductSelectListAsync();
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductEntity product, IFormFile? imageFile)
        {
            if (!ModelState.IsValid) return View(product);

            product.PartitionKey = Partition;
            product.RowKey ??= Guid.NewGuid().ToString("N");

            if (imageFile != null && imageFile.Length > 0)
            {
                try
                {
                    product.ImageBlobUrl = await _blobService.UploadAsync(imageFile);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error uploading image in Create");
                    ModelState.AddModelError("", "Failed to upload image.");
                    return View(product);
                }
            }

            await _tableService.CreateProductAsync(product);

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var product = await _tableService.GetProductByIdAsync(id);
            if (product == null) return NotFound();

            return View(product);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, ProductEntity product, IFormFile? imageFile)
        {
            if (id != product.RowKey) return NotFound();

            if (!ModelState.IsValid) return View(product);

            if (imageFile != null && imageFile.Length > 0)
            {
                try
                {
                    product.ImageBlobUrl = await _blobService.UploadAsync(imageFile);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error uploading image in Edit");
                    ModelState.AddModelError("", "Failed to upload image.");
                    return View(product);
                }
            }

           
            product.PartitionKey = Partition;

            try
            {
                await _tableService.UpdateProductAsync(product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating product with ID {ProductId}", id);
                ModelState.AddModelError("", "Failed to update product.");
                return View(product);
            }

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var product = await _tableService.GetProductByIdAsync(id);
            if (product == null) return NotFound();

            return View(product);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var product = await _tableService.GetProductByIdAsync(id);
            if (product == null) return NotFound();

            if (!string.IsNullOrEmpty(product.ImageBlobUrl))
            {
                try
                {
                    string name = GetBlobNameFromUrl(product.ImageBlobUrl);
                    if (!string.IsNullOrEmpty(name))
                        await _blobService.DeleteAsync(name);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete blob during product delete for {ProductId}", id);
                }
            }

            await _tableService.DeleteProductAsync(id);

            return RedirectToAction(nameof(Index));
        }

       
        private string GetBlobNameFromUrl(string urlOrName)
        {
            if (string.IsNullOrWhiteSpace(urlOrName)) return string.Empty;

            if (Uri.TryCreate(urlOrName, UriKind.Absolute, out var uri))
            {
                var localPath = uri.LocalPath;
                var filename = Path.GetFileName(localPath);
                return string.IsNullOrEmpty(filename) ? string.Empty : Uri.UnescapeDataString(filename);
            }

            return urlOrName;
        }
    }
}
