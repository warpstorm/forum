using Forum.Contracts;
using Forum.Core.Models.Errors;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Net;
using System.Net.Mail;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;

namespace Forum.ExternalClients.Smtp {
	class SmtpEmailSender : IEmailSender {
		public bool Ready { get; }

		SmtpEmailSenderOptions Options { get; }
		ILogger Logger { get; }

		public SmtpEmailSender(
			IOptions<SmtpEmailSenderOptions> optionsAccessor,
			ILogger<SmtpEmailSender> logger
		) {
			Options = optionsAccessor.Value;
			Logger = logger;

			Ready = !string.IsNullOrWhiteSpace(Options.SmtpHost)
				&& !string.IsNullOrWhiteSpace(Options.SmtpUser)
				&& !string.IsNullOrWhiteSpace(Options.SmtpPassword)
				&& !string.IsNullOrWhiteSpace(Options.FromName)
				&& !string.IsNullOrWhiteSpace(Options.FromAddress);
		}

		public async Task<bool> SendEmailAsync(string email, string subject, string message) {
			if (!Ready) {
				throw new HttpInternalServerError("EmailSender is not ready.");
			}

			return await Send(email, subject, message) is null;
		}

		public async Task<string> SendTestEmailAsync(string email) {
			if (!Ready) {
				return "Email isn't set up on this site.";
			}

			return await Send(email, "Test email", "This is a test email from the forum. If you can read it, email is working.");
		}

		/// <summary>Returns null if the mail server accepted the email, or the reason it didn't.</summary>
		async Task<string> Send(string email, string subject, string message) {
			// The connection must be encrypted; sending fails if the server doesn't offer it.
			using var client = new SmtpClient(Options.SmtpHost, Options.SmtpPort) {
				EnableSsl = true,
				Credentials = new NetworkCredential(Options.SmtpUser, Options.SmtpPassword)
			};

			using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));

			try {
				using var mail = new MailMessage {
					From = new MailAddress(Options.FromAddress, Options.FromName),
					Subject = subject,
					Body = message,
					IsBodyHtml = true
				};

				mail.To.Add(new MailAddress(email));

				await client.SendMailAsync(mail, timeout.Token);
				return null;
			}
			catch (Exception e) {
				Logger.LogCritical(e, "Error sending email.");
				return e is OperationCanceledException ? "The mail server took too long to answer." : e.GetBaseException().Message;
			}
		}

		public Task<bool> SendEmailConfirmationAsync(string email, string link) {
			return SendEmailAsync(
				email,
				"Confirm your email",
				$"Please confirm your account by clicking this link: <a href='{HtmlEncoder.Default.Encode(link)}'>link</a>.");
		}
	}
}
