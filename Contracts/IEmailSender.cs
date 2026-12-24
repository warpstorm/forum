using System.Threading.Tasks;

namespace Forum.Contracts {
	public interface IEmailSender {
		bool Ready { get; }

		/// <summary>Sends a test email. Returns null if the mail server accepted it, or the reason it wasn't sent.</summary>
		Task<string> SendTestEmailAsync(string email);

		/// <summary>Returns whether the mail server accepted the email. Failures are logged.</summary>
		Task<bool> SendEmailAsync(string email, string subject, string message);
		Task<bool> SendEmailConfirmationAsync(string email, string link);
	}
}