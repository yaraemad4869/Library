using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Library.Models
{
    public class Book
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [Required(ErrorMessage ="Title is required")]
        [MaxLength(50, ErrorMessage ="Title cannot exceed 50 characters")]
        public string Title { get; set; }
        public string Author { get; set; }
        public uint PublishedYear { get; set; }
        [MaxLength(30, ErrorMessage ="Genre cannot exceed 30 characters")]
        public string Genre { get; set; }
    }
}
