using Forum.Core.Extensions;
using Forum.Core.Models.Errors;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace Forum.Services.Middleware {
	public class HttpStatusCodeHandler {
		RequestDelegate _next { get; }
		IWebHostEnvironment Environment { get; }
		ILogger<HttpStatusCodeHandler> Log { get; }

		public HttpStatusCodeHandler(
			RequestDelegate next,
			IWebHostEnvironment environment,
			ILogger<HttpStatusCodeHandler> log
		) {
			next.ThrowIfNull(nameof(next));
			_next = next;
			Environment = environment;
			Log = log;
		}

		public async Task Invoke(HttpContext context) {
			try {
				await _next(context);
			}
			catch (Exception exception) {
				if (context.Response.HasStarted) {
					throw new Exception($"An exception was caught after the response started.", exception);
				}

				HttpException error;

				if (exception is HttpException) {
					error = exception as HttpException;
				}
				else {
					error = new HttpInternalServerError(exception);
				}

				var isServerError = error.StatusCode >= 500;

				if (isServerError) {
					Log.LogError(exception, "Request failed. Reference: {Reference}", context.TraceIdentifier);
				}

				context.Response.Clear();

				// The base HttpException doesn't define a status code.
				context.Response.StatusCode = error.StatusCode >= 400 ? error.StatusCode : 400;
				context.Response.Headers.Clear();

				context.Response.ContentType = error.ContentType;

				// Stack traces are for developers only. Visitors get the message and a reference to find it in the log.
				var body = Environment.IsDevelopment() ? exception.ToString()
					: isServerError ? $"An error occurred. Reference: {context.TraceIdentifier}"
					: error.Message;

				await context.Response.WriteAsync(body);

				return;
			}
		}
	}
}