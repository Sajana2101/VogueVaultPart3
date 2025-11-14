
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using VogueVaultPOE.Services;

public class ContractsController : Controller
{
    private readonly FileShareService _fileService;

    public ContractsController(FileShareService fileService)
    {
        _fileService = fileService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var files = await _fileService.ListFilesAsync();
        return View(files);
    }



    [HttpPost]
    public async Task<IActionResult> Upload(IFormFile signedFile)
    {
        if (signedFile == null || signedFile.Length == 0)
        {
            TempData["Error"] = "No file selected.";
            return RedirectToAction("Index");
        }

        await _fileService.UploadFileAsync(signedFile);
        TempData["Message"] = "File uploaded successfully!";
        return RedirectToAction("Index");
    }
}
