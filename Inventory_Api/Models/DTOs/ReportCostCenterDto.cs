using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Inventory_Api.Models.DTOs
{
    // مدل‌های جدید برای گزارش مراکز هزینه
    public class CostCenterSummaryReport
    {
        public int CostCenterId { get; set; }
        public string CostCenterName { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }
        public int TransactionCount { get; set; }
        public int TotalItemsIssued { get; set; }
        public DateTime? FirstTransactionDate { get; set; }
        public DateTime? LastTransactionDate { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class CostCenterTransactionReport
    {
        public int TransactionId { get; set; }
        public int CostCenterId { get; set; }
        public string CostCenterName { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string ProductMainCode { get; set; }
        public int BrandId { get; set; }
        public string BrandName { get; set; }
        public int WarehouseId { get; set; }
        public string WarehouseName { get; set; }
        public int Quantity { get; set; }
        public string Reason { get; set; }
        public DateTime OperationDate { get; set; }
        public int CreatedBy { get; set; }
        public string CreatedByName { get; set; }
    }

    public class CostCenterAnalysisReport
    {
        public int TotalCostCenters { get; set; }
        public int ActiveCostCenters { get; set; }
        public int TotalTransactions { get; set; }
        public int TotalItemsIssued { get; set; }
        public decimal AverageTransactionsPerCostCenter { get; set; }
        public DateTime? FirstTransactionOverall { get; set; }
        public DateTime? LastTransactionOverall { get; set; }
        public DateTime GeneratedAt { get; set; }
    }
}
