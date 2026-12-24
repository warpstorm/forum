using Forum.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Forum.ExternalClients.Smtp {
	public static class SmtpEmailSenderStartupExtension {
		public static IServiceCollection AddSmtpEmailSender(this IServiceCollection services, IConfiguration configuration) {
			services.Configure<SmtpEmailSenderOptions>(configuration);
			services.AddTransient<IEmailSender, SmtpEmailSender>();

			return services;
		}
	}
}
