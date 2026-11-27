using EMS.WebApp.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EMS.WebApp.Services
{
    /// <summary>
    /// Thread-safe domain service managing medicine stock deductions, multi-batch FIFO allocations,
    /// batch-level tracking, and stock restorations with plant isolation enforcement.
    /// </summary>
    public class MedicineStockService : IMedicineStockService
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<MedicineStockService>? _logger;

        public MedicineStockService(ApplicationDbContext db, ILogger<MedicineStockService>? logger = null)
        {
            _db = db;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<int> GetAvailableStockAsync(int indentItemId, int? userPlantId = null)
        {
            try
            {
                _logger?.LogInformation("🔍 Getting available stock for IndentItemId {IndentItemId} using FIFO logic (Plant: {PlantId})",
                    indentItemId, userPlantId);

                var query = from batch in _db.CompounderIndentBatches
                            join item in _db.CompounderIndentItems on batch.IndentItemId equals item.IndentItemId
                            join indent in _db.CompounderIndents on item.IndentId equals indent.IndentId
                            where batch.IndentItemId == indentItemId && batch.AvailableStock > 0
                            select new
                            {
                                batch.AvailableStock,
                                batch.ExpiryDate,
                                batch.BatchNo,
                                indent.plant_id
                            };

                if (userPlantId.HasValue)
                {
                    query = query.Where(x => x.plant_id == userPlantId.Value);
                }

                // FIFO: earliest expiry date first, then batch number
                var result = await query
                    .OrderBy(x => x.ExpiryDate)
                    .ThenBy(x => x.BatchNo)
                    .FirstOrDefaultAsync();

                if (result != null)
                {
                    _logger?.LogInformation("✅ FIFO Stock found for IndentItemId {IndentItemId}: {AvailableStock} units (Batch: {BatchNo}, Expiry: {ExpiryDate})",
                        indentItemId, result.AvailableStock, result.BatchNo, result.ExpiryDate.ToString("dd/MM/yyyy"));
                    return result.AvailableStock;
                }

                _logger?.LogWarning("⚠️ No available stock found for IndentItemId {IndentItemId} in plant {PlantId}",
                    indentItemId, userPlantId);
                return 0;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "❌ Error getting available stock for item {IndentItemId}: {Message}",
                    indentItemId, ex.Message);
                return 0;
            }
        }

        /// <inheritdoc />
        public async Task<bool> UpdateAvailableStockAsync(int indentItemId, int quantityUsed, int? userPlantId = null)
        {
            try
            {
                _logger?.LogInformation("🔄 Updating available stock for IndentItemId {IndentItemId}, using {QuantityUsed} units with FIFO logic (Plant: {PlantId})",
                    indentItemId, quantityUsed, userPlantId);

                var query = from cib in _db.CompounderIndentBatches
                            join item in _db.CompounderIndentItems on cib.IndentItemId equals item.IndentItemId
                            join indent in _db.CompounderIndents on item.IndentId equals indent.IndentId
                            where cib.IndentItemId == indentItemId && cib.AvailableStock > 0
                            select new
                            {
                                Batch = cib,
                                indent.plant_id,
                                cib.ExpiryDate,
                                cib.BatchNo
                            };

                if (userPlantId.HasValue)
                {
                    query = query.Where(x => x.plant_id == userPlantId.Value);
                }

                var batches = await query
                    .OrderBy(x => x.ExpiryDate)
                    .ThenBy(x => x.BatchNo)
                    .ToListAsync();

                if (!batches.Any())
                {
                    _logger?.LogWarning("❌ Compounder indent item {IndentItemId} not found or no available stock for plant {PlantId}",
                        indentItemId, userPlantId);
                    return false;
                }

                int totalAvailable = batches.Sum(b => b.Batch.AvailableStock);
                if (totalAvailable < quantityUsed)
                {
                    _logger?.LogWarning("❌ Insufficient total stock across batches. Total Available: {TotalAvailable}, Requested: {Requested}",
                        totalAvailable, quantityUsed);
                    return false;
                }

                int remainingToDeduct = quantityUsed;
                foreach (var item in batches)
                {
                    if (remainingToDeduct <= 0) break;

                    var batch = item.Batch;
                    int deductAmount = Math.Min(batch.AvailableStock, remainingToDeduct);
                    batch.AvailableStock -= deductAmount;
                    remainingToDeduct -= deductAmount;

                    _db.CompounderIndentBatches.Update(batch);
                }

                await _db.SaveChangesAsync();

                _logger?.LogInformation("✅ FIFO Stock updated successfully for IndentItemId {IndentItemId}: Deducted {QuantityUsed} units across batches.",
                    indentItemId, quantityUsed);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "❌ Error updating available stock for item {IndentItemId}: {Message}",
                    indentItemId, ex.Message);
                return false;
            }
        }

        /// <inheritdoc />
        public async Task<bool> UpdateAvailableStockByBatchIdAsync(int batchId, int quantityUsed, int? userPlantId = null)
        {
            try
            {
                _logger?.LogInformation("🔄 [BATCH] Deducting {QuantityUsed} units from BatchId {BatchId} (Plant: {PlantId})",
                    quantityUsed, batchId, userPlantId);

                var query = _db.CompounderIndentBatches
                    .Include(b => b.CompounderIndentItem)
                        .ThenInclude(i => i.CompounderIndent)
                    .Where(b => b.BatchId == batchId);

                if (userPlantId.HasValue)
                {
                    query = query.Where(b => b.CompounderIndentItem.CompounderIndent.plant_id == userPlantId.Value);
                }

                var batch = await query.FirstOrDefaultAsync();

                if (batch == null)
                {
                    _logger?.LogWarning("❌ [BATCH] Batch {BatchId} not found in plant {PlantId}", batchId, userPlantId);
                    return false;
                }

                if (batch.AvailableStock < quantityUsed)
                {
                    _logger?.LogWarning("❌ [BATCH] Insufficient stock in batch {BatchId}. Available: {Available}, Requested: {Requested}",
                        batchId, batch.AvailableStock, quantityUsed);
                    return false;
                }

                var oldStock = batch.AvailableStock;
                batch.AvailableStock -= quantityUsed;

                _db.CompounderIndentBatches.Update(batch);
                await _db.SaveChangesAsync();

                _logger?.LogInformation("✅ [BATCH] Stock deducted from BatchId {BatchId}: {OldStock} → {NewStock} (-{QuantityUsed}, Batch: {BatchNo})",
                    batchId, oldStock, batch.AvailableStock, quantityUsed, batch.BatchNo);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "❌ [BATCH] Error deducting stock from batch {BatchId}: {Message}", batchId, ex.Message);
                return false;
            }
        }

        /// <inheritdoc />
        public async Task<bool> RestoreStockByBatchIdAsync(int batchId, int quantityToRestore, int? userPlantId = null, bool saveChanges = false)
        {
            try
            {
                _logger?.LogInformation("🔄 [BATCH] Restoring {QuantityToRestore} units to BatchId {BatchId} (Plant: {PlantId})",
                    quantityToRestore, batchId, userPlantId);

                var query = _db.CompounderIndentBatches.AsQueryable();

                if (userPlantId.HasValue)
                {
                    query = query
                        .Include(b => b.CompounderIndentItem)
                            .ThenInclude(i => i.CompounderIndent)
                        .Where(b => b.CompounderIndentItem.CompounderIndent.plant_id == userPlantId.Value);
                }

                var batch = await query.FirstOrDefaultAsync(b => b.BatchId == batchId);

                if (batch == null)
                {
                    _logger?.LogWarning("❌ [BATCH] Batch {BatchId} not found for stock restore", batchId);
                    return false;
                }

                var oldStock = batch.AvailableStock;
                batch.AvailableStock += quantityToRestore;

                _db.CompounderIndentBatches.Update(batch);

                if (saveChanges)
                {
                    await _db.SaveChangesAsync();
                }

                _logger?.LogInformation("✅ [BATCH] Stock restored to BatchId {BatchId}: {OldStock} → {NewStock} (+{QuantityToRestore}, Batch: {BatchNo})",
                    batchId, oldStock, batch.AvailableStock, quantityToRestore, batch.BatchNo);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "❌ [BATCH] Error restoring stock to batch {BatchId}: {Message}", batchId, ex.Message);
                return false;
            }
        }

        /// <inheritdoc />
        public async Task<bool> RestoreStockFifoAsync(int medItemId, int quantityToRestore, int? userPlantId = null, bool saveChanges = false)
        {
            try
            {
                _logger?.LogInformation("🔄 [FIFO RESTORE] Restoring {QuantityToRestore} units for MedItemId {MedItemId} (Plant: {PlantId})",
                    quantityToRestore, medItemId, userPlantId);

                var query = _db.CompounderIndentBatches
                    .Include(b => b.CompounderIndentItem)
                        .ThenInclude(i => i.CompounderIndent)
                    .Where(b => b.CompounderIndentItem.MedItemId == medItemId);

                if (userPlantId.HasValue)
                {
                    query = query.Where(b => b.CompounderIndentItem.CompounderIndent.plant_id == userPlantId.Value);
                }

                var indentBatch = await query
                    .OrderBy(b => b.ExpiryDate)
                    .ThenBy(b => b.BatchNo)
                    .FirstOrDefaultAsync();

                if (indentBatch != null)
                {
                    var oldStock = indentBatch.AvailableStock;
                    indentBatch.AvailableStock += quantityToRestore;
                    _db.CompounderIndentBatches.Update(indentBatch);

                    if (saveChanges)
                    {
                        await _db.SaveChangesAsync();
                    }

                    _logger?.LogInformation("🔄 [FIFO RESTORE] Restored stock for Medicine ID {MedItemId}: {OldStock} → {NewStock} (+{QuantityToRestore}, Batch: {BatchNo})",
                        medItemId, oldStock, indentBatch.AvailableStock, quantityToRestore, indentBatch.BatchNo);
                    return true;
                }

                _logger?.LogWarning("⚠️ [FIFO RESTORE] Could not find batch to restore stock for Medicine ID {MedItemId}", medItemId);
                return false;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "❌ [FIFO RESTORE] Error restoring FIFO stock for item {MedItemId}: {Message}", medItemId, ex.Message);
                return false;
            }
        }
    }
}

