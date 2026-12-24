using Forum.Controllers;
using Forum.Data.Contexts;
using Forum.Extensions;
using Forum.ExternalClients.AzureStorage;
using Forum.ExternalClients.Imgur;
using Forum.ExternalClients.Recaptcha;
using Forum.ExternalClients.Smtp;
using Forum.ExternalClients.YouTube;
using Forum.Services;
using Forum.Services.Filters;
using Jdenticon.AspNetCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using System;
namespace Forum {
	using DataModels = Data.Models;

	public class Startup {
		IConfiguration Configuration { get; }

		public Startup(IConfiguration configuration) => Configuration = configuration;

		public void ConfigureServices(IServiceCollection services) {
			services.AddDbContextPool<ApplicationDbContext>(
				options => options.UseSqlServer(GetDbConnectionString(), sql => sql.EnableRetryOnFailure(
					maxRetryCount: 6,
					maxRetryDelay: TimeSpan.FromSeconds(30),
					// 0 is a connection cut off during login, which happens just after the site restarts. It isn't retried by default.
					errorNumbersToAdd: new[] { 0 }
				))
			);

			services.AddIdentity<DataModels.ApplicationUser, DataModels.ApplicationRole>(options => {
				options.Password.RequireDigit = false;
				options.Password.RequireLowercase = false;
				options.Password.RequireUppercase = false;
				options.Password.RequireNonAlphanumeric = false;
				options.Password.RequiredLength = 10;
				options.SignIn.RequireConfirmedEmail = false;
			})
				.AddEntityFrameworkStores<ApplicationDbContext>()
				.AddDefaultTokenProviders();

			services.ConfigureApplicationCookie(options => options.LoginPath = $"/{nameof(Account)}/{nameof(Account.Login)}");

			services.Configure<MvcOptions>(options => {
				//options.Filters.Add<RequireRemoteHttpsAttribute>();
				options.Filters.Add<UserContextActionFilter>();

				var policy = new AuthorizationPolicyBuilder()
				 .RequireAuthenticatedUser()
				 .Build();

				options.Filters.Add(new AuthorizeFilter(policy));
			});

			services.AddForum();
			services.AddRecaptcha(Configuration);
			services.AddAzureStorageClient(Configuration);

			services.AddSmtpEmailSender(Configuration);
			services.AddImgurClient(Configuration);
			services.AddYouTubeClient();

			services.AddDistributedMemoryCache();
			services.AddSession();
			services.AddSignalR();

			services.AddMvc(options => options.EnableEndpointRouting = false)
				.AddNewtonsoftJson();
		}

		public void Configure(IApplicationBuilder app, IWebHostEnvironment env, ILogger<Startup> log) {
			if (env.IsDevelopment()) {
				log.LogInformation("Environment is development.");

				app.UseDeveloperExceptionPage();
			}
			else {
				log.LogInformation("Environment is not development.");

				app.UseExceptionHandler("/Home/Error");
			}

			app.UseJdenticon();
			app.UseStaticFiles();
			app.UseRouting();
			app.UseAuthentication();
			app.UseAuthorization();
			app.UseSession();
			app.UseForum();

			app.UseEndpoints(endpoints => {
				endpoints.MapHub<ForumHub>("/Hub");
			});

			app.UseMvc(routes => {
				routes.Routes.Add(new ForumRouter(app, routes.DefaultHandler));

				routes.MapRoute(
					name: "default",
					template: "{controller}/{action}/{id?}/{page?}/{target?}");
			});
		}

		string GetDbConnectionString() {
			// Loads from the environment
			var dbConnectionString = Configuration[Constants.InternalKeys.DbConnection];

			// Or use the one defined in ConnectionStrings setting of app configuration.
			if (string.IsNullOrEmpty(dbConnectionString)) {
				dbConnectionString = Configuration.GetConnectionString(Constants.InternalKeys.DbConnection);
			}

			return dbConnectionString;
		}
	}
}