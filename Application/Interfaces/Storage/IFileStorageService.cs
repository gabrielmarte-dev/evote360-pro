using Microsoft.AspNetCore.Http;

namespace Application.Interfaces.Storage;

public interface IFileStorageService
{
    Task<string> SaveFileAsync(IFormFile file, string folderName);
    void DeleteFile(string fileUrl);
}
