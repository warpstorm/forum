namespace Forum.ExternalClients.Smtp {
	class SmtpEmailSenderOptions {
		public string SmtpHost { get; set; }
		public int SmtpPort { get; set; } = 587;
		public string SmtpUser { get; set; }
		public string SmtpPassword { get; set; }
		public string FromAddress { get; set; }
		public string FromName { get; set; }
	}
}
