namespace WebApplication1.Services.Interfaces
{
    public interface ICloudinaryService
    {
        Task<List<string>> UploadImagesAsync(List<IFormFile> files, string folder = "products");
        Task<bool> DeleteImageAsync(string publicId);
        Task<string> UploadImageAsync(IFormFile file, string folder = "products");
    }
}