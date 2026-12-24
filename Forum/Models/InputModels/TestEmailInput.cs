using System.ComponentModel.DataAnnotations;

namespace Forum.Models.InputModels {
	public class TestEmailInput {
		[Required]
		[EmailAddress]
		public string Email { get; set; }
	}
}
