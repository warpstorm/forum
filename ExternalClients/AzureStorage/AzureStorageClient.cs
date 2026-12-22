using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Forum.Contracts;
using SkiaSharp;
using System;
using System.IO;
using System.Threading.Tasks;

namespace Forum.ExternalClients.AzureStorage {
	class AzureStorageClient : IImageStore {
		BlobServiceClient BlobServiceClient { get; }

		public AzureStorageClient(BlobServiceClient blobServiceClient) => BlobServiceClient = blobServiceClient;

		public async Task<string> Save(IImageStoreSaveOptions options) {
			var container = BlobServiceClient.GetBlobContainerClient(options.ContainerName);
			await container.CreateIfNotExistsAsync(PublicAccessType.Blob);

			var blob = container.GetBlobClient(options.FileName);
			var exists = (await blob.ExistsAsync()).Value;
			var expired = false;

			if (exists) {
				var properties = await blob.GetPropertiesAsync();
				expired = properties.Value.LastModified < DateTimeOffset.Now.AddDays(-14);
			}

			if (!exists || options.Overwrite || expired) {
				var uploadOptions = new BlobUploadOptions {
					HttpHeaders = new BlobHttpHeaders { ContentType = options.ContentType }
				};

				if (options.MaxDimension > 0) {
					using var resized = Resize(options);
					await blob.UploadAsync(resized, uploadOptions);
				}
				else {
					options.InputStream.Position = 0;
					await blob.UploadAsync(options.InputStream, uploadOptions);
				}
			}

			return blob.Uri.AbsoluteUri;
		}

		public async Task Delete(IImageStoreDeleteOptions options) {
			var container = BlobServiceClient.GetBlobContainerClient(options.ContainerName);

			if (await container.ExistsAsync()) {
				await container.GetBlobClient(options.Path).DeleteIfExistsAsync();
			}
		}

		static MemoryStream Resize(IImageStoreSaveOptions options) {
			using var src = SKBitmap.Decode(options.InputStream)
				?? throw new ArgumentException("The file is not a supported image.");

			var ratio = 1D * options.MaxDimension / Math.Max(src.Width, src.Height);
			var width = Math.Max(1, Convert.ToInt32(src.Width * ratio));
			var height = Math.Max(1, Convert.ToInt32(src.Height * ratio));

			using var target = src.Resize(new SKImageInfo(width, height), new SKSamplingOptions(SKCubicResampler.CatmullRom));
			using var image = SKImage.FromBitmap(target);
			using var png = image.Encode(SKEncodedImageFormat.Png, 100);

			var output = new MemoryStream();
			png.SaveTo(output);
			output.Position = 0;
			return output;
		}
	}
}
