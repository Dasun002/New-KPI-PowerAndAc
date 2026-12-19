using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace backend.Models
{
    [Table("PlatformDataEditLog", Schema = "dbo")]
    public class PlatformDataEditLog
    {
        [Key]
        public long Id { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        public byte PageId { get; set; }
        public Page? Page { get; set; }

        public short Year { get; set; }
        public byte Month { get; set; }
        public DateTime EditedAt { get; set; }
    }
}
