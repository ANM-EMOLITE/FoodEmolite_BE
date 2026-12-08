using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using FoodEmolite.Application.ExternalService.Interfaces;
using FoodEmolite.Shared.Responses;
using Microsoft.AspNetCore.Http;


namespace FoodEmolite.Application.ExternalService
{
    public class CloudinaryService : ICloudinaryService
    {
        private static readonly Transformation UploadLimit = new Transformation().Width(1280).Height(1280).Crop("limit").Quality("auto");

        private readonly Cloudinary _imageCloudinary;

        public CloudinaryService(CloudinaryImageService imageService)
        {
            _imageCloudinary = imageService.Cloudinary;
        }

        public string BuildImageUrl(string publicId)
        {
            return _imageCloudinary.Api.UrlImgUp
                .Transform(new Transformation()
                    .Quality("auto")
                    .FetchFormat("auto"))
                .BuildUrl(publicId);
        }

        public async Task<BaseResponse<string>> UploadProfileImageAsync(IFormFile file)
        {
            var response = new BaseResponse<string>();

            await using var stream = file.OpenReadStream();

            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(file.FileName, stream),
                Folder = "FOOD_PROJECT/IMAGES/PROFILES",
                Transformation = UploadLimit
            };

            var result = await _imageCloudinary.UploadAsync(uploadParams);

            if (result.Error != null)
            {
                throw new Exception(result.Error.Message);
            }

            if (result.SecureUrl == null)
            {
                throw new Exception("Upload failed. SecureUrl is null.");
            }

            response.Data = result.PublicId;

            return BaseResponse<string>.Success(result.PublicId, "Created success");
        }

        public async Task<BaseResponse<string>> UploadProductImageAsync(IFormFile file)
        {
            var response = new BaseResponse<string>();

            await using var stream = file.OpenReadStream();

            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(file.FileName, stream),
                Folder = "FOOD_PROJECT/IMAGES/PRODUCTS",
                Transformation = UploadLimit
            };

            var result = await _imageCloudinary.UploadAsync(uploadParams);

            if (result.Error != null)
            {
                throw new Exception(result.Error.Message);
            }

            if (result.SecureUrl == null)
            {
                throw new Exception("Upload failed. SecureUrl is null.");
            }

            response.Data = result.PublicId;

            return BaseResponse<string>.Success(result.PublicId, "Created success");
        }

        public async Task<string> UploadReviewImageAsync(IFormFile file)
        {
            await using var stream = file.OpenReadStream();

            var result = await _imageCloudinary.UploadAsync(new ImageUploadParams
            {
                File = new FileDescription(file.FileName, stream),
                Folder = "FOOD_PROJECT/IMAGES/REVIEWS",
                Transformation = UploadLimit
            });

            if (result.Error != null || result.PublicId == null)
                throw new Exception(result.Error?.Message ?? "Upload failed");

            return result.PublicId;
        }

        public async Task<BaseResponse<string>> UploadStoreImageAsync(IFormFile file)
        {
            await using var stream = file.OpenReadStream();

            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(file.FileName, stream),
                Folder = "FOOD_PROJECT/IMAGES/STORES",
                Transformation = UploadLimit
            };

            var result = await _imageCloudinary.UploadAsync(uploadParams);

            if (result.Error != null)
                throw new Exception(result.Error.Message);

            if (result.SecureUrl == null)
                throw new Exception("Upload failed. SecureUrl is null.");

            return BaseResponse<string>.Success(
                result.PublicId,
                "Created success");
        }
    }
}
