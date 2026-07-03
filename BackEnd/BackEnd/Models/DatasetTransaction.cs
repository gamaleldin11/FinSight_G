using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackEnd.Models
{
    public class DatasetTransaction
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public long Id { get; set; }

        public DateTime Date { get; set; }
        public int ClientId { get; set; }
        public int CardId { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [MaxLength(50)]
        public string UseChip { get; set; } = string.Empty;

        public int MerchantId { get; set; }

        [MaxLength(100)]
        public string MerchantCity { get; set; } = string.Empty;

        [MaxLength(100)]
        public string MerchantState { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Zip { get; set; } = string.Empty;

        public int Mcc { get; set; }

        [MaxLength(200)]
        public string Errors { get; set; } = string.Empty;
    }
}
