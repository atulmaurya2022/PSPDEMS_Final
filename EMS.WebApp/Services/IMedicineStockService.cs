namespace EMS.WebApp.Services
{
    /// <summary>
    /// Centralized domain service for medicine batch stock operations, FIFO deductions,
    /// and stock restorations across diagnosis workflows.
    /// </summary>
    public interface IMedicineStockService
    {
        /// <summary>
        /// Retrieves the available stock for a specific compounder indent item using FIFO logic.
        /// </summary>
        Task<int> GetAvailableStockAsync(int indentItemId, int? userPlantId = null);

        /// <summary>
        /// Deducts quantity from available stock using FIFO logic (earliest expiry first),
        /// correctly supporting distribution across multiple batches if necessary.
        /// </summary>
        Task<bool> UpdateAvailableStockAsync(int indentItemId, int quantityUsed, int? userPlantId = null);

        /// <summary>
        /// Deducts quantity from a specific batch by its unique BatchId.
        /// </summary>
        Task<bool> UpdateAvailableStockByBatchIdAsync(int batchId, int quantityUsed, int? userPlantId = null);

        /// <summary>
        /// Restores quantity back to a specific batch by its unique BatchId.
        /// </summary>
        Task<bool> RestoreStockByBatchIdAsync(int batchId, int quantityToRestore, int? userPlantId = null, bool saveChanges = false);

        /// <summary>
        /// Legacy fallback: restores quantity to earliest batch using FIFO logic for items without BatchId.
        /// </summary>
        Task<bool> RestoreStockFifoAsync(int medItemId, int quantityToRestore, int? userPlantId = null, bool saveChanges = false);
    }
}

