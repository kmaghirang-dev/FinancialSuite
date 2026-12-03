using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinancialSuite.Domain.Entities
{
    public class DropDownDetail
    {
        [Key]
        public Guid DropDownDetailId { get; set; }
        public Guid DropDownCategoryId { get; set; }
        // Parent value in the ledger category tree: a top-level category points to Money In / Money Out, a subcategory
        // to its category, and so on to any depth. Null for values outside a tree.
        public Guid? ParentDropDownDetailId { get; set; }
        [MaxLength(100)]
        public string Code { get; set; } = string.Empty;
        [MaxLength(100)]
        public string DisplayValue { get; set; } = string.Empty;
        [MaxLength(100)]
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
        [MaxLength(100)]
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime DateUpdated { get; set; }
        public bool IsActive { get; set; }
        // Loan types only: advance from overpayments is applied automatically to months that come due (auto-debit loans).
        public bool SupportsAutoDeduction { get; set; }
        // Payment methods only: offered when recording money in / money out (a method can be used for both).
        public bool ForMoneyIn { get; set; } = true;
        public bool ForMoneyOut { get; set; } = true;
        public DropDownCategory? DropDownCategory { get; set; }
        public DropDownDetail? ParentDropDownDetail { get; set; }
        public List<DropDownDetail> ChildDropDownDetails { get; set; } = new List<DropDownDetail>();
    }
}
