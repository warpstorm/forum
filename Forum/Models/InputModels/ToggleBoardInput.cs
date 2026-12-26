namespace Forum.Models.InputModels {
	public class ToggleBoardInput {
		public int BoardId { get; set; }
		public int TopicId { get; set; }

		/// <summary>Whether the topic should end up in the board, which makes it safe to send again. Left out, it switches.</summary>
		public bool? Assigned { get; set; }
	}
}