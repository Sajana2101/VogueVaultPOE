using Microsoft.AspNetCore.Mvc;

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
        var contracts = await _fileService.ListFilesAsync();
        return View(contracts);
    }

    [HttpPost]
    public async Task<IActionResult> Index(IFormFile signedFile)
    {
        if (signedFile != null && signedFile.Length > 0)
        {
            using var stream = signedFile.OpenReadStream();
            await _fileService.UploadAsync(signedFile.FileName, stream);
            TempData["Message"] = "Signed contract uploaded successfully!";
        }

        var contracts = await _fileService.ListFilesAsync();
        return View(contracts);
    }

    public async Task<IActionResult> Download(string fileName)
    {
        var fileStream = await _fileService.DownloadAsync(fileName);
        return File(fileStream, "application/octet-stream", fileName);
    }
}
