using System.ComponentModel.DataAnnotations;

namespace HRRagSystem.Models
{
    public class RetrievalRequestDTO
    {
        [Required]
        [StringLength(maximumLength:2000, MinimumLength = 3,ErrorMessage = "Please enter a query with at least 3 characters (maximum 2000).")]
        public required string UserQuery { get; set; }
    }
}
