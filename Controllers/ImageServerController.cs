using GALerp_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.RegularExpressions;

namespace GALerp_API.Controllers
{
    [Authorize] // JWT only
    [Route("api/[controller]")]
    [ApiController]
    public class ImageServerController : ControllerBase
    {
        //private static readonly string BasePath = @"C:\GALerp Data";
        private static readonly string BasePath = @"D:\Share Data";

        [HttpPost]
        public IActionResult Upload([FromBody] ImageUploadModel request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.Base64Image) ||
                string.IsNullOrWhiteSpace(request.FileName) ||
                string.IsNullOrWhiteSpace(request.FolderName))
                return BadRequest("Invalid input");

            if (ContainsInvalidPath(request.FolderName) || ContainsInvalidPath(request.FileName))
                return BadRequest("Invalid path");

            try
            {
                byte[] imageBytes = Convert.FromBase64String(request.Base64Image);

                var folderPath = Path.Combine(BasePath, request.FolderName);
                Directory.CreateDirectory(folderPath);

                var filePath = Path.Combine(folderPath, request.FileName);
                System.IO.File.WriteAllBytes(filePath, imageBytes);

                return Ok(new
                {
                    status = "success",
                    message = "Image saved successfully",
                    fileName = request.FileName,
                    savedPath = filePath
                });
            }
            catch (FormatException)
            {
                return BadRequest("Invalid base64 data");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { status = "error", message = ex.Message });
            }
        }

        [HttpGet("download")]
        public IActionResult GetImage([FromQuery] string folder, [FromQuery] string file)
        {
            if (ContainsInvalidPath(folder) || ContainsInvalidPath(file))
                return BadRequest("Invalid path");

            var filePath = Path.Combine(BasePath, folder, file);

            if (!System.IO.File.Exists(filePath))
                return NotFound();

            var bytes = System.IO.File.ReadAllBytes(filePath);
            var contentType = GetContentType(file);

            return File(bytes, contentType);
        }

        [HttpDelete("delete")]
        public IActionResult DeleteImage([FromQuery] string folder, [FromQuery] string file)
        {
            if (ContainsInvalidPath(folder) || ContainsInvalidPath(file))
                return BadRequest("Invalid path");

            var filePath = Path.Combine(BasePath, folder, file);

            if (!System.IO.File.Exists(filePath))
                return NotFound();

            System.IO.File.Delete(filePath);
            return Ok(new { status = "success", file });
        }

        private static bool ContainsInvalidPath(string input)
            => input.Contains("..") || input.Contains("/") || input.Contains("\\");

        private static string GetContentType(string fileName)
        {
            return Path.GetExtension(fileName).ToLower() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                _ => "application/octet-stream"
            };
        }
    }
}
