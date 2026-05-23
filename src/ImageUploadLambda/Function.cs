using Amazon.Lambda.Core;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.S3;
using Amazon.S3.Model;
using System.Text.Json;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace ImageUploadLambda;
public class Function
{
    private readonly IAmazonS3 _s3Client;

    public Function()
    {
        _s3Client = new AmazonS3Client();
    }

    public class UploadRequest
{
    public string Image { get; set; }
}

    public async Task<APIGatewayHttpApiV2ProxyResponse> FunctionHandler(APIGatewayHttpApiV2ProxyRequest request, ILambdaContext context)
    {
        try
        {
            if(string.IsNullOrEmpty(request.Body))
            {
                
            }
            var requestModel = JsonSerializer.Deserialize<UploadRequest>(request.Body);
            if(requestModel?.Image is null)
            {
                return new APIGatewayHttpApiV2ProxyResponse
                {
                StatusCode = 400,
                Body = $"Please provide the image base64 string in json"
                };
            }
            byte [] fileBytes;
            try
            {
                 fileBytes = Convert.FromBase64String(requestModel.Image);
            }
            catch
            {
                 return new APIGatewayHttpApiV2ProxyResponse
                {
                    StatusCode = 400,
                    Body = "Invalid Base64 image"
                };
            }
            if (fileBytes.Length > 5 * 1024 * 1024)
            {
                return new APIGatewayHttpApiV2ProxyResponse
                {
                    StatusCode = 400,
                    Body = "File size exceeds limit"
                };
            }

            if (!IsValidImage(fileBytes))
            {
                return new APIGatewayHttpApiV2ProxyResponse
                {
                    StatusCode = 400,
                    Body = "Only JPEG and PNG images are allowed"
                };
            }

            var key = $"uploads/{Guid.NewGuid()}.jpg";
            var bucketName = Environment.GetEnvironmentVariable("BUCKET_NAME");
            var putRequest = new PutObjectRequest
            {
                BucketName = bucketName,
                Key = key,
                InputStream = new MemoryStream(fileBytes),
                ContentType = "image/jpeg"
            };

            await _s3Client.PutObjectAsync(putRequest);

            return new APIGatewayHttpApiV2ProxyResponse
            {
                StatusCode = 200,
                Body = $"Uploaded successfully: {key}"
            };
        }
        catch (Exception ex)
        {
            return new APIGatewayHttpApiV2ProxyResponse
            {
                StatusCode = 500,
                Body = ex.Message
            };
        }
    }

    private static bool IsValidImage(byte[] imageBytes)
    {
        // JPEG
        if (imageBytes.Length > 3 &&
            imageBytes[0] == 0xFF &&
            imageBytes[1] == 0xD8 &&
            imageBytes[2] == 0xFF)
        {
            return true;
        }

        // PNG
        if (imageBytes.Length > 8 &&
            imageBytes[0] == 0x89 &&
            imageBytes[1] == 0x50 &&
            imageBytes[2] == 0x4E &&
            imageBytes[3] == 0x47)
        {
            return true;
        }

        return false;
    }
    
}