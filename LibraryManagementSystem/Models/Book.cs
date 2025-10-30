using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagementSystem.Models
{
    [Table("Books")]
    public class Book
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(255)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string Author { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Category { get; set; }

        [MaxLength(50)]
        public string? ISBN { get; set; }

        [Column(TypeName = "VARCHAR(MAX)")]
        public string? Description { get; set; }

        [Required]
        public int SubmittedByUserId { get; set; }

        public DateTime SubmittedDate { get; set; } = DateTime.Now;

        [Required]
        public BookStatus Status { get; set; } = BookStatus.Pending;

        public int? ReviewedByUserId { get; set; }

        public DateTime? ReviewedDate { get; set; }

        public virtual List<UploadedDocument> Documents { get; set; } = new List<UploadedDocument>();
        public virtual List<BookReview> Reviews { get; set; } = new List<BookReview>();

        [NotMapped]
        public string SubmittedBy { get; set; } = string.Empty;

        [NotMapped]
        public string ReviewedBy { get; set; } = string.Empty;
    }
}