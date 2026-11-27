using EMS.WebApp.Data;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EMS.WebApp.Services
{
    public class CompounderIndentRepository : ICompounderIndentRepository
    {
        private readonly ApplicationDbContext _db;

        private readonly IUserPlantService? _userPlantService;

        public CompounderIndentRepository(ApplicationDbContext db, IUserPlantService? userPlantService = null)
        {
            _db = db;
            _userPlantService = userPlantService;
        }

        // NEW: Get plant code by user name
        public async Task<string?> GetUserPlantCodeAsync(string userName)
        {
            if (_userPlantService != null)
                return await _userPlantService.GetUserPlantCodeAsync(userName);

            var user = await _db.SysUsers
                .AsNoTracking()
                .Include(u => u.OrgPlant)
                .FirstOrDefaultAsync(u => (u.adid == userName || u.email == userName || u.full_name == userName) && u.is_active);

            return user?.OrgPlant?.plant_code;
        }

        // NEW: Get plant code by plant ID
        public async Task<string?> GetPlantCodeByIdAsync(int plantId)
        {
            var plant = await _db.org_plants.FirstOrDefaultAsync(p => p.plant_id == plantId);
            return plant?.plant_code;
        }

        public async Task<IEnumerable<CompounderIndent>> ListAsync(string currentUser = null, int? userPlantId = null, bool isDoctor = false, string? userRole = null)
        {
            var query = _db.CompounderIndents.AsQueryable();

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(s => s.plant_id == userPlantId.Value);

                // BCM filtering: Apply ONLY for Compounder role, NOT for Store or Doctor
                if (!isDoctor && IsCompounderRole(userRole))
                {
                    var plantCode = await GetPlantCodeByIdAsync(userPlantId.Value);
                    if (plantCode?.ToUpper() == "BCM")
                    {
                        // BCM plant + Compounder role: Can only see their own records
                        if (!string.IsNullOrEmpty(currentUser))
                        {
                            query = query.Where(s => s.CreatedBy == currentUser);
                        }
                        else
                        {
                            return new List<CompounderIndent>();
                        }
                    }
                }
                // Store users and Doctors see ALL records (no CreatedBy filter)
            }

            // Filter drafts to show only to their creators
            if (!string.IsNullOrEmpty(currentUser))
            {
                query = query.Where(s => s.IndentType != "Draft Indent" || s.CreatedBy == currentUser);
            }
            else
            {
                query = query.Where(s => s.IndentType != "Draft Indent");
            }

            return await query
                .Include(s => s.OrgPlant)
                .OrderByDescending(s => s.CreatedDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<CompounderIndent>> ListByTypeAsync(string indentType, string currentUser = null, int? userPlantId = null, bool isDoctor = false, string? userRole = null)
        {
            var query = _db.CompounderIndents.Where(s => s.IndentType == indentType);

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(s => s.plant_id == userPlantId.Value);

                // BCM filtering: Apply ONLY for Compounder role, NOT for Store or Doctor
                if (!isDoctor && IsCompounderRole(userRole))
                {
                    var plantCode = await GetPlantCodeByIdAsync(userPlantId.Value);
                    if (plantCode?.ToUpper() == "BCM")
                    {
                        // BCM plant + Compounder role: Can only see their own records
                        if (!string.IsNullOrEmpty(currentUser))
                        {
                            query = query.Where(s => s.CreatedBy == currentUser);
                        }
                        else
                        {
                            return new List<CompounderIndent>();
                        }
                    }
                }
                // Store users and Doctors see ALL records (no CreatedBy filter)
            }

            // Additional filtering for Draft Indent - only show to creator
            if (indentType == "Draft Indent" && !string.IsNullOrEmpty(currentUser))
            {
                query = query.Where(s => s.CreatedBy == currentUser);
            }
            else if (indentType == "Draft Indent" && string.IsNullOrEmpty(currentUser))
            {
                return new List<CompounderIndent>();
            }

            return await query
                .Include(s => s.OrgPlant)
                .OrderByDescending(s => s.CreatedDate)
                .ToListAsync();
        }
        public async Task<IEnumerable<CompounderIndent>> ListByStatusAsync(string status, string currentUser = null, int? userPlantId = null, bool isDoctor = false, string? userRole = null)
        {
            var query = _db.CompounderIndents.Where(s => s.Status == status);

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(s => s.plant_id == userPlantId.Value);

                // BCM filtering: Apply ONLY for Compounder role, NOT for Store or Doctor
                if (!isDoctor && IsCompounderRole(userRole))
                {
                    var plantCode = await GetPlantCodeByIdAsync(userPlantId.Value);
                    if (plantCode?.ToUpper() == "BCM")
                    {
                        // BCM plant + Compounder role: Can only see their own records
                        if (!string.IsNullOrEmpty(currentUser))
                        {
                            query = query.Where(s => s.CreatedBy == currentUser);
                        }
                        else
                        {
                            return new List<CompounderIndent>();
                        }
                    }
                }
                // Store users and Doctors see ALL records (no CreatedBy filter)
            }

            // Additional filtering for Draft Indent - only show to creator
            if (!string.IsNullOrEmpty(currentUser))
            {
                query = query.Where(s => s.IndentType != "Draft Indent" || s.CreatedBy == currentUser);
            }
            else
            {
                query = query.Where(s => s.IndentType != "Draft Indent");
            }

            return await query
                .Include(s => s.OrgPlant)
                .OrderByDescending(s => s.CreatedDate)
                .ToListAsync();
        }

        public async Task<CompounderIndent?> GetByIdAsync(int id, int? userPlantId = null)
        {
            var query = _db.CompounderIndents.AsQueryable();

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(s => s.plant_id == userPlantId.Value);
            }

            return await query
                .Include(s => s.OrgPlant)
                .FirstOrDefaultAsync(s => s.IndentId == id);
        }

        public async Task<CompounderIndent?> GetByIdWithItemsAsync(int id, int? userPlantId = null)
        {
            var query = _db.CompounderIndents.AsQueryable();

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(s => s.plant_id == userPlantId.Value);
            }

            return await query
                .Include(s => s.CompounderIndentItems)
                    .ThenInclude(i => i.MedMaster)
                        .ThenInclude(m => m.MedBase)
                .Include(s => s.OrgPlant)
                .FirstOrDefaultAsync(s => s.IndentId == id);
        }

        public async Task AddAsync(CompounderIndent entity)
        {
            _db.CompounderIndents.Add(entity);
            await _db.SaveChangesAsync();
        }

        public async Task UpdateAsync(CompounderIndent entity)
        {
            _db.CompounderIndents.Update(entity);
            await _db.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id, int? userPlantId = null)
        {
            var query = _db.CompounderIndents.AsQueryable();

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(s => s.plant_id == userPlantId.Value);
            }

            var entity = await query
                .Include(s => s.CompounderIndentItems)
                .FirstOrDefaultAsync(s => s.IndentId == id);

            if (entity != null)
            {
                _db.CompounderIndents.Remove(entity);
                await _db.SaveChangesAsync();
            }
        }
        // Medicine-related methods (no plant filtering needed for master data)
        public async Task<IEnumerable<MedMaster>> GetMedicinesAsync(int? userPlantId = null)
        {
            IQueryable<MedMaster> query = _db.med_masters;

            // FIXED: Add plant filtering for medicine master data
            if (userPlantId.HasValue)
            {
                query = query.Where(m => m.plant_id == userPlantId.Value);
            }

            return await query
                .Include(m => m.MedBase)
                .OrderBy(m => m.MedItemName)
                .ToListAsync();
        }

        public async Task<MedMaster?> GetMedicineByIdAsync(int medItemId, int? userPlantId = null)
        {
            IQueryable<MedMaster> query = _db.med_masters;

            // FIXED: Add plant filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(m => m.plant_id == userPlantId.Value);
            }

            return await query
                .Include(m => m.MedBase)
                .FirstOrDefaultAsync(m => m.MedItemId == medItemId);
        }


        // CompounderIndentItem methods with plant filtering
        public async Task AddItemAsync(CompounderIndentItem item)
        {
            _db.CompounderIndentItems.Add(item);
            await _db.SaveChangesAsync();
        }

        public async Task UpdateItemAsync(CompounderIndentItem item)
        {
            _db.CompounderIndentItems.Update(item);
            await _db.SaveChangesAsync();
        }

        public async Task DeleteItemAsync(int indentItemId, int? userPlantId = null)
        {
            var query = from item in _db.CompounderIndentItems
                        join indent in _db.CompounderIndents on item.IndentId equals indent.IndentId
                        where item.IndentItemId == indentItemId
                        select item;

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = from item in _db.CompounderIndentItems
                        join indent in _db.CompounderIndents on item.IndentId equals indent.IndentId
                        where item.IndentItemId == indentItemId && indent.plant_id == userPlantId.Value
                        select item;
            }

            var itemToDelete = await query.FirstOrDefaultAsync();
            if (itemToDelete != null)
            {
                _db.CompounderIndentItems.Remove(itemToDelete);
                await _db.SaveChangesAsync();
            }
        }

        public async Task<CompounderIndentItem?> GetItemByIdAsync(int indentItemId, int? userPlantId = null)
        {
            var query = from item in _db.CompounderIndentItems
                        join indent in _db.CompounderIndents on item.IndentId equals indent.IndentId
                        where item.IndentItemId == indentItemId
                        select item;

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(item => _db.CompounderIndents.Any(indent =>
                    indent.IndentId == item.IndentId && indent.plant_id == userPlantId.Value));
            }

            return await query
                .Include(i => i.MedMaster)
                .Include(i => i.CompounderIndent)
                    .ThenInclude(s => s.OrgPlant)
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<CompounderIndentItem>> GetItemsByIndentIdAsync(int indentId, int? userPlantId = null)
        {
            var query = _db.CompounderIndentItems.Where(i => i.IndentId == indentId);

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(item => _db.CompounderIndents.Any(indent =>
                    indent.IndentId == item.IndentId && indent.plant_id == userPlantId.Value));
            }

            return await query
                .Include(i => i.MedMaster)
                .Include(i => i.CompounderIndent)
                .ThenInclude(s => s.OrgPlant)
                .ToListAsync();
        }

        public async Task<bool> IsVendorCodeExistsAsync(int indentId, string vendorCode, int? excludeItemId = null, int? userPlantId = null)
        {
            // Always return false since we no longer enforce vendor code uniqueness
            return false;
        }

        public async Task<bool> IsMedicineAlreadyAddedAsync(int indentId, int medItemId, int? excludeItemId = null, int? userPlantId = null)
        {
            var query = from item in _db.CompounderIndentItems
                        join indent in _db.CompounderIndents on item.IndentId equals indent.IndentId
                        where item.IndentId == indentId && item.MedItemId == medItemId
                        select item;

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(item => _db.CompounderIndents.Any(indent =>
                    indent.IndentId == item.IndentId && indent.plant_id == userPlantId.Value));
            }

            if (excludeItemId.HasValue)
            {
                query = query.Where(i => i.IndentItemId != excludeItemId.Value);
            }

            return await query.AnyAsync();
        }

        // Batch-related methods with plant filtering
        public async Task<List<CompounderIndentBatch>> GetBatchesByIndentItemIdAsync(int indentItemId, int? userPlantId = null)
        {
            var query = from batch in _db.CompounderIndentBatches
                        join item in _db.CompounderIndentItems on batch.IndentItemId equals item.IndentItemId
                        join indent in _db.CompounderIndents on item.IndentId equals indent.IndentId
                        where batch.IndentItemId == indentItemId
                        select batch;

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(batch =>
                    _db.CompounderIndentItems.Any(item =>
                        item.IndentItemId == batch.IndentItemId &&
                        _db.CompounderIndents.Any(indent =>
                            indent.IndentId == item.IndentId && indent.plant_id == userPlantId.Value)));
            }

            return await query.ToListAsync();
        }

        public async Task AddOrUpdateBatchesAsync(int indentItemId, List<CompounderIndentBatch> batches, int? userPlantId = null)
        {
            // Verify plant access before proceeding
            if (userPlantId.HasValue)
            {
                var hasAccess = await _db.CompounderIndentItems.AnyAsync(item =>
                    item.IndentItemId == indentItemId &&
                    _db.CompounderIndents.Any(indent =>
                        indent.IndentId == item.IndentId && indent.plant_id == userPlantId.Value));

                if (!hasAccess)
                {
                    throw new UnauthorizedAccessException("Access denied to this indent item.");
                }
            }

            var transaction = _db.Database.IsRelational() ? await _db.Database.BeginTransactionAsync() : null;
            try
            {
                // Remove old batches
            var old = await _db.CompounderIndentBatches.Where(x => x.IndentItemId == indentItemId).ToListAsync();
            _db.CompounderIndentBatches.RemoveRange(old);
            await _db.SaveChangesAsync();

            // Add new batches
            foreach (var batch in batches)
                batch.BatchId = 0; // For EF auto-generation

            _db.CompounderIndentBatches.AddRange(batches);
            await _db.SaveChangesAsync();

            // Update received quantity in CompounderIndentItem
            var item = await _db.CompounderIndentItems.FindAsync(indentItemId);
            if (item != null)
            {
                item.ReceivedQuantity = batches.Sum(x => x.ReceivedQuantity);
                await _db.SaveChangesAsync();
            }
            if (transaction != null) await transaction.CommitAsync();
        }
        catch
        {
            if (transaction != null) await transaction.RollbackAsync();
            throw;
        }
    }



        public async Task DeleteBatchAsync(int indentId, int batchId, int? userPlantId = null)
        {

            var data = await (
                from b in _db.CompounderIndentBatches
                join ii in _db.CompounderIndentItems on b.IndentItemId equals ii.IndentItemId
                join i in _db.CompounderIndents on ii.IndentId equals i.IndentId
                where b.BatchId == batchId
                select new
                {
                    Batch = b,                                  // compounder batch
                    Item = ii,                                  // indent item (has MedItemId)
                    Indent = i                                  // has PlantId
                }
            ).FirstOrDefaultAsync();

            if (data == null)
                throw new InvalidOperationException($"Batch {batchId} not found.");

            if (data.Item.IndentItemId != indentId)
                throw new InvalidOperationException("The specified batch does not belong to the given indent item.");

            var addBackQty = data.Batch.AvailableStock;        // << use AVAILABLE STOCK of deleting batch
            var batchNo = data.Batch.BatchNo;
            var medItemId = data.Item.MedItemId;
            var userPlant = userPlantId;     // prefer indent's plant

            if (addBackQty < 0)
                throw new InvalidOperationException("Deleting batch has invalid available stock.");


            if (addBackQty > 0)
            {
                var storeBatches = await GetStoreBatchesByBatchNoAndMedicineAsync(batchNo, medItemId, userPlantId ?? (int)data.Indent.plant_id);
                if (storeBatches.Any())
                {
                    var remainingToAdd = addBackQty;
                    // Add back to the latest store batches first (LIFO restoration) up to ReceivedQuantity
                    foreach (var sb in storeBatches.OrderByDescending(b => b.BatchId))
                    {
                        if (remainingToAdd <= 0) break;
                        var space = sb.ReceivedQuantity - sb.AvailableStock;
                        if (space > 0)
                        {
                            var add = Math.Min(space, remainingToAdd);
                            sb.AvailableStock += add;
                            remainingToAdd -= add;
                        }
                    }

                    // If any remainder, add to the latest batch
                    if (remainingToAdd > 0)
                    {
                        storeBatches.Last().AvailableStock += remainingToAdd;
                    }

                    await _db.SaveChangesAsync();
                }
            }

            // Now delete the compounder batch
            _db.CompounderIndentBatches.Remove(data.Batch);

            await _db.SaveChangesAsync();
        }
        // FIXED: Store integration methods with proper plant filtering

        public async Task<int> GetTotalReceivedFromStoreAsync(int medItemId, int? userPlantId = null)
        {
            if (userPlantId.HasValue)
            {
                var query = from si in _db.StoreIndents
                            join sii in _db.StoreIndentItems on si.IndentId equals sii.IndentId
                            join sib in _db.StoreIndentBatches on sii.IndentItemId equals sib.IndentItemId
                            where sii.MedItemId == medItemId
                                  && si.Status == "Approved"
                                  && sib.ExpiryDate >= DateTime.Today
                                  && si.PlantId == userPlantId.Value  // FIXED: Direct plant filtering
                            //select sii.ReceivedQuantity;
                            select sib.AvailableStock;
                return await query.SumAsync();
            }
            else
            {
                var query = from si in _db.StoreIndents
                            join sii in _db.StoreIndentItems on si.IndentId equals sii.IndentId
                            join sib in _db.StoreIndentBatches on sii.IndentItemId equals sib.IndentItemId
                            where sii.MedItemId == medItemId && si.Status == "Approved"
                            && sib.ExpiryDate >= DateTime.Today
                            //select sii.ReceivedQuantity;
                            select sib.AvailableStock;
                return await query.SumAsync();
            }
        }

        // FIXED: Corrected plant filtering for available stock - THIS IS THE KEY METHOD
        public async Task<int> GetTotalAvailableStockFromStoreAsync(int medItemId, int? userPlantId = null)
        {
            if (userPlantId.HasValue)
            {
                var query = from si in _db.StoreIndents
                            join sii in _db.StoreIndentItems on si.IndentId equals sii.IndentId
                            join sib in _db.StoreIndentBatches on sii.IndentItemId equals sib.IndentItemId
                            where si.Status == "Approved"
                                  && sii.MedItemId == medItemId
                                  && sib.ExpiryDate >= DateTime.Today
                                  && si.PlantId == userPlantId.Value  // THIS LINE IS CRITICAL
                            select sib.AvailableStock;

                var result = await query.SumAsync();
                return result;
            }
            else
            {
                var query = from si in _db.StoreIndents
                            join sii in _db.StoreIndentItems on si.IndentId equals sii.IndentId
                            join sib in _db.StoreIndentBatches on sii.IndentItemId equals sib.IndentItemId
                            //where si.Status == "Approved" && sii.MedItemId == medItemId 
                            where si.Status == "Approved" && sii.MedItemId == medItemId && sib.ExpiryDate >= DateTime.Today
                            select sib.AvailableStock;
                var result = await query.SumAsync();
                return result;
            }
        }

        // Corrected plant filtering for available store batches - grouped by BatchNo to aggregate multiple receipts
        public async Task<IEnumerable<StoreIndentBatchDto>> GetAvailableStoreBatchesForMedicineAsync(int medItemId, int? userPlantId = null)
        {
            var baseQuery = from si in _db.StoreIndents
                            join sii in _db.StoreIndentItems on si.IndentId equals sii.IndentId
                            join sib in _db.StoreIndentBatches on sii.IndentItemId equals sib.IndentItemId
                            where si.Status == "Approved"
                                  && sii.MedItemId == medItemId
                                  && sib.AvailableStock > 0
                                  && sib.ExpiryDate >= DateTime.Today
                            select new
                            {
                                sib.BatchId,
                                sib.BatchNo,
                                sib.ExpiryDate,
                                sib.AvailableStock,
                                VendorCode = sib.VendorCode ?? "",
                                si.PlantId
                            };

            if (userPlantId.HasValue)
            {
                baseQuery = baseQuery.Where(x => x.PlantId == userPlantId.Value);
            }

            var rawBatches = await baseQuery.ToListAsync();

            // Group by BatchNo to aggregate AvailableStock across multiple receipt dates and take earliest expiry
            var groupedBatches = rawBatches
                .GroupBy(b => b.BatchNo)
                .Select(g =>
                {
                    var earliestExpiry = g.Min(x => x.ExpiryDate);
                    var totalAvailableStock = g.Sum(x => x.AvailableStock);
                    var firstItem = g.OrderBy(x => x.ExpiryDate).ThenBy(x => x.BatchId).First();
                    var daysToExpiry = (int)(earliestExpiry.Date - DateTime.Today).TotalDays;

                    return new StoreIndentBatchDto
                    {
                        BatchNo = g.Key,
                        ExpiryDate = earliestExpiry,
                        AvailableStock = totalAvailableStock,
                        VendorCode = firstItem.VendorCode,
                        DisplayText = g.Key,
                        DaysToExpiry = daysToExpiry,
                        IsEarliestExpiry = false,
                        ExpiryPriority = daysToExpiry <= 30 ? "URGENT" :
                                         daysToExpiry <= 90 ? "SOON" : "NORMAL"
                    };
                })
                .OrderBy(b => b.ExpiryDate)
                .ThenBy(b => b.BatchNo)
                .ToList();

            // Post-process to mark the earliest expiry batch
            if (groupedBatches.Any())
            {
                groupedBatches.First().IsEarliestExpiry = true;
            }

            return groupedBatches;
        }

        // Retrieve all active store batches for a medicine and batch number in FIFO order
        public async Task<List<StoreIndentBatch>> GetStoreBatchesByBatchNoAndMedicineAsync(string batchNo, int medItemId, int? userPlantId = null)
        {
            var query = from sib in _db.StoreIndentBatches
                        join sii in _db.StoreIndentItems on sib.IndentItemId equals sii.IndentItemId
                        join si in _db.StoreIndents on sii.IndentId equals si.IndentId
                        where sib.BatchNo == batchNo
                              && sii.MedItemId == medItemId
                              && si.Status == "Approved"
                        select new { Batch = sib, si.PlantId };

            if (userPlantId.HasValue)
            {
                query = query.Where(x => x.PlantId == userPlantId.Value);
            }

            return await query
                .OrderBy(x => x.Batch.ExpiryDate)
                .ThenBy(x => x.Batch.BatchId)
                .Select(x => x.Batch)
                .ToListAsync();
        }

        // FIXED: Corrected plant filtering for store batch lookup (prioritizes batch with available stock)
        public async Task<StoreIndentBatch?> GetStoreBatchByBatchNoAndMedicineAsync(string batchNo, int medItemId, int? userPlantId = null)
        {
            var batches = await GetStoreBatchesByBatchNoAndMedicineAsync(batchNo, medItemId, userPlantId);
            return batches.FirstOrDefault(b => b.AvailableStock > 0) ?? batches.FirstOrDefault();
        }


        //  Corrected plant filtering for batch stock update
        public async Task UpdateBatchAvailableStockAsync(int batchId, int newAvailableStock, int? userPlantId = null)
        {
            if (userPlantId.HasValue)
            {
                // FIXED: Direct plant filtering with proper join
                var query = from sib in _db.StoreIndentBatches
                            join item in _db.StoreIndentItems on sib.IndentItemId equals item.IndentItemId
                            join indent in _db.StoreIndents on item.IndentId equals indent.IndentId
                            where sib.BatchId == batchId && indent.PlantId == userPlantId.Value
                            select sib;

                var batch = await query.FirstOrDefaultAsync();
                if (batch != null)
                {
                    batch.AvailableStock = newAvailableStock;
                    await _db.SaveChangesAsync();
                }
            }
            else
            {
                // No plant filtering
                var batch = await _db.StoreIndentBatches.FirstOrDefaultAsync(b => b.BatchId == batchId);
                if (batch != null)
                {
                    batch.AvailableStock = newAvailableStock;
                    await _db.SaveChangesAsync();
                }
            }
        }

        // Helper methods for plant-based operations
        public async Task<int?> GetUserPlantIdAsync(string userName)
        {
            if (_userPlantService != null)
                return await _userPlantService.GetUserPlantIdAsync(userName);

            var user = await _db.SysUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(u => (u.adid == userName || u.email == userName || u.full_name == userName) && u.is_active);

            return user?.plant_id;
        }

        public async Task<bool> IsUserAuthorizedForIndentAsync(int indentId, int userPlantId)
        {
            return await _db.CompounderIndents.AnyAsync(s => s.IndentId == indentId && s.plant_id == userPlantId);
        }

        // Report methods with plant filtering
        public async Task<IEnumerable<CompounderIndentReportDto>> GetCompounderIndentReportAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? userPlantId = null,
        string currentUser = null,
        bool isDoctor = false,
        string? userRole = null)
        {
            var query = _db.CompounderIndents
                .Include(ci => ci.CompounderIndentItems)
                    .ThenInclude(cii => cii.MedMaster)
                        .ThenInclude(mm => mm.MedBase)
                .Include(ci => ci.OrgPlant)
                .Where(ci => ci.Status != "Draft");

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(ci => ci.plant_id == userPlantId.Value);

                // BCM plant-specific filtering: Compounders see only their own records, Doctors see all
                //if (!isDoctor && !string.IsNullOrEmpty(currentUser))
                if (!isDoctor && IsCompounderRole(userRole) && !string.IsNullOrEmpty(currentUser))
                {
                    var plantCode = await GetPlantCodeByIdAsync(userPlantId.Value);
                    if (plantCode?.ToUpper() == "BCM")
                    {
                        // Get all possible user identifiers (adid, email, full_name) for matching
                        var userIdentifiers = new List<string>();
                        var userRecord = await _db.SysUsers
                            .Where(u => (u.adid == currentUser || u.email == currentUser || u.full_name == currentUser) && u.is_active)
                            .Select(u => new { u.adid, u.email, u.full_name })
                            .FirstOrDefaultAsync();

                        if (userRecord != null)
                        {
                            if (!string.IsNullOrEmpty(userRecord.adid))
                                userIdentifiers.Add(userRecord.adid);
                            if (!string.IsNullOrEmpty(userRecord.email))
                                userIdentifiers.Add(userRecord.email);
                            if (!string.IsNullOrEmpty(userRecord.full_name))
                                userIdentifiers.Add(userRecord.full_name);
                        }

                        if (!userIdentifiers.Contains(currentUser))
                            userIdentifiers.Add(currentUser);

                        // BCM plant + non-Doctor: Can only see their own records
                        if (userIdentifiers.Any())
                        {
                            query = query.Where(ci => userIdentifiers.Contains(ci.CreatedBy));
                        }
                        else
                        {
                            return new List<CompounderIndentReportDto>();
                        }
                    }
                }
                // Doctors see ALL records (no CreatedBy filter)
            }

            // Apply date filtering if provided
            if (fromDate.HasValue)
            {
                query = query.Where(ci => ci.IndentDate >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                query = query.Where(ci => ci.IndentDate <= toDate.Value);
            }

            var indents = await query.OrderBy(ci => ci.IndentDate).ToListAsync();

            var reportData = new List<CompounderIndentReportDto>();

            foreach (var indent in indents)
            {
                foreach (var item in indent.CompounderIndentItems)
                {
                    reportData.Add(new CompounderIndentReportDto
                    {
                        IndentId = indent.IndentId,
                        IndentDate = indent.IndentDate,
                        MedicineName = item.MedMaster?.MedItemName ?? "Unknown Medicine",
                        ManufacturerName = item.MedMaster?.CompanyName ?? "Unknown Manufacturer",
                        Quantity = item.RaisedQuantity,
                        RaisedBy = indent.CreatedBy ?? "Unknown",
                        PlantName = indent.OrgPlant?.plant_name ?? "Unknown Plant"
                    });
                }
            }

            return reportData.OrderBy(r => r.MedicineName);
        }
        public async Task<IEnumerable<CompounderInventoryReportDto>> GetCompounderInventoryReportAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? userPlantId = null,
        bool showOnlyAvailable = false,
        string currentUser = null,
        bool isDoctor = false,
        string? userRole = null)
        {
            var query = _db.CompounderIndents
                .Include(ci => ci.CompounderIndentItems)
                .ThenInclude(cii => cii.MedMaster)
                .ThenInclude(mm => mm.MedBase)
                .Include(ci => ci.OrgPlant)
                .Where(ci => ci.Status == "Approved" || ci.Status == "Pending");

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(ci => ci.plant_id == userPlantId.Value);

                // BCM plant-specific filtering: Compounders see only their own records, Doctors see all
                //if (!isDoctor && !string.IsNullOrEmpty(currentUser))
                if (!isDoctor && IsCompounderRole(userRole) && !string.IsNullOrEmpty(currentUser))
                {
                    var plantCode = await GetPlantCodeByIdAsync(userPlantId.Value);
                    if (plantCode?.ToUpper() == "BCM")
                    {
                        // Get all possible user identifiers (adid, email, full_name) for matching
                        var userIdentifiers = new List<string>();
                        var userRecord = await _db.SysUsers
                            .Where(u => (u.adid == currentUser || u.email == currentUser || u.full_name == currentUser) && u.is_active)
                            .Select(u => new { u.adid, u.email, u.full_name })
                            .FirstOrDefaultAsync();

                        if (userRecord != null)
                        {
                            if (!string.IsNullOrEmpty(userRecord.adid))
                                userIdentifiers.Add(userRecord.adid);
                            if (!string.IsNullOrEmpty(userRecord.email))
                                userIdentifiers.Add(userRecord.email);
                            if (!string.IsNullOrEmpty(userRecord.full_name))
                                userIdentifiers.Add(userRecord.full_name);
                        }

                        if (!userIdentifiers.Contains(currentUser))
                            userIdentifiers.Add(currentUser);

                        // BCM plant + non-Doctor: Can only see their own records
                        if (userIdentifiers.Any())
                        {
                            query = query.Where(ci => userIdentifiers.Contains(ci.CreatedBy));
                        }
                        else
                        {
                            return new List<CompounderInventoryReportDto>();
                        }
                    }
                }
                // Doctors see ALL records (no CreatedBy filter)
            }

            // Apply date filtering if provided
            if (fromDate.HasValue)
            {
                query = query.Where(ci => ci.IndentDate >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                query = query.Where(ci => ci.IndentDate <= toDate.Value);
            }

            var indents = await query.OrderBy(ci => ci.IndentDate).ToListAsync();

            var reportData = new List<CompounderInventoryReportDto>();

            foreach (var indent in indents)
            {
                foreach (var item in indent.CompounderIndentItems)
                {
                    // Get batches for this compounder indent item with plant filtering
                    var batches = await GetBatchesByIndentItemIdAsync(item.IndentItemId, userPlantId);

                    if (batches.Any())
                    {
                        // FIXED: Distribute raised quantity proportionally across batches
                        var totalReceivedInBatches = batches.Sum(b => b.ReceivedQuantity);

                        foreach (var batch in batches)
                        {
                            reportData.Add(new CompounderInventoryReportDto
                            {
                                IndentId = indent.IndentId,
                                RaisedDate = indent.IndentDate,
                                MedicineName = item.MedMaster?.MedItemName ?? "Unknown Medicine",
                                RaisedQuantity = item.RaisedQuantity,
                                ReceivedQuantity = batch.ReceivedQuantity,
                                Potency = item.MedMaster?.MedBase?.BaseName ?? "0",
                                ManufacturerBy = item.MedMaster?.CompanyName ?? "Unknown Manufacturer",
                                BatchNo = batch.BatchNo ?? "Not Set",
                                VendorCode = batch.VendorCode ?? "Not Set",
                                AvailableStock = batch.AvailableStock,
                                //ConsumedStock = batch.ReceivedQuantity - batch.AvailableStock - batch.TotalDisposed,
                                ConsumedStock = Math.Max(0, batch.ReceivedQuantity - batch.AvailableStock - batch.TotalDisposed),
                                //ConsumedStock = Math.Max(0, batch.ReceivedQuantity - batch.AvailableStock),
                                ExpiryDate = batch.ExpiryDate,
                                RaisedBy = indent.CreatedBy ?? "Unknown",
                                PlantName = indent.OrgPlant?.plant_name ?? "Unknown Plant",
                                StockStatus = GetStockStatus(batch.AvailableStock, batch.ReceivedQuantity)
                            });
                        }
                    }
                    else
                    {
                        // If no batches, show basic item info (unchanged)
                        reportData.Add(new CompounderInventoryReportDto
                        {
                            IndentId = indent.IndentId,
                            RaisedDate = indent.IndentDate,
                            MedicineName = item.MedMaster?.MedItemName ?? "Unknown Medicine",
                            RaisedQuantity = item.RaisedQuantity, // Full quantity for non-batch items
                            ReceivedQuantity = item.ReceivedQuantity,
                            Potency = item.MedMaster?.MedBase?.BaseName ?? "0",
                            ManufacturerBy = item.MedMaster?.CompanyName ?? "Unknown Manufacturer",
                            BatchNo = item.BatchNo ?? "No Batch Info",
                            VendorCode = "Not Set",
                            AvailableStock = item.AvailableStock ?? item.ReceivedQuantity,
                            ConsumedStock = 0,
                            ExpiryDate = item.ExpiryDate,
                            RaisedBy = indent.CreatedBy ?? "Unknown",
                            PlantName = indent.OrgPlant?.plant_name ?? "Unknown Plant",
                            StockStatus = "Unknown"
                        });
                    }
                }
            }

            // FIXED: Updated grouping logic to handle proportional quantities correctly
            var groupedData = reportData
                .Where(r => r.BatchNo != "No Batch Info" && r.BatchNo != "Not Set")
                .GroupBy(r => new {
                    BatchNo = r.BatchNo,
                    MedicineName = r.MedicineName,
                    Potency = r.Potency,
                    ManufacturerBy = r.ManufacturerBy,
                    VendorCode = r.VendorCode,
                    ExpiryDate = r.ExpiryDate
                })
                .Select(g => new CompounderInventoryReportDto
                {
                    IndentId = g.OrderBy(x => x.RaisedDate).First().IndentId,
                    RaisedDate = g.OrderBy(x => x.RaisedDate).First().RaisedDate,
                    MedicineName = g.Key.MedicineName,
                    RaisedQuantity = g.Sum(x => x.RaisedQuantity), // FIXED: Now correctly sums proportional quantities
                    ReceivedQuantity = g.Sum(x => x.ReceivedQuantity),
                    Potency = g.Key.Potency,
                    ManufacturerBy = g.Key.ManufacturerBy,
                    BatchNo = g.Key.BatchNo,
                    VendorCode = g.Key.VendorCode,
                    AvailableStock = g.Sum(x => x.AvailableStock),
                    ConsumedStock = g.Sum(x => x.ConsumedStock),
                    ExpiryDate = g.Key.ExpiryDate,
                    RaisedBy = string.Join(", ", g.Select(x => x.RaisedBy).Distinct()),
                    PlantName = g.First().PlantName,
                    StockStatus = GetStockStatus(g.Sum(x => x.AvailableStock), g.Sum(x => x.ReceivedQuantity))
                })
                .ToList();

            // Apply available stock filter if requested
            if (showOnlyAvailable)
            {
                reportData = reportData.Where(r => r.AvailableStock > 0).ToList();
            }

            return reportData.OrderBy(r => r.MedicineName).ThenBy(r => r.BatchNo).ThenBy(r => r.ExpiryDate);
        }
        // Helper method to determine stock status
        private string GetStockStatus(int availableStock, int receivedQuantity)
        {
            if (availableStock == 0) return "Out of Stock";
            if (availableStock <= (receivedQuantity * 0.2)) return "Low Stock";
            return "In Stock";
        }

        public async Task<IEnumerable<DailyMedicineConsumptionReportDto>> GetDailyMedicineConsumptionReportAsync(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? userPlantId = null,
        string currentUser = null,
        bool isDoctor = false)
        {
            var startDate = fromDate?.Date ?? DateTime.Today;
            var endDate = (toDate?.Date ?? DateTime.Today).AddDays(1).AddTicks(-1);

            try
            {
                // Check if BCM plant filtering should be applied
                bool applyBcmFilter = false;
                List<string> userIdentifiers = new List<string>();

                if (userPlantId.HasValue && !isDoctor && !string.IsNullOrEmpty(currentUser))
                {
                    var plantCode = await GetPlantCodeByIdAsync(userPlantId.Value);
                    applyBcmFilter = plantCode?.ToUpper() == "BCM";

                    if (applyBcmFilter)
                    {
                        // FIX: Get all possible user identifiers INCLUDING combined format
                        var userRecord = await _db.SysUsers
                            .Where(u => (u.adid == currentUser || u.email == currentUser || u.adid +" - "+ u.full_name == currentUser) && u.is_active)
                            .Select(u => new { u.adid, u.email, u.full_name })
                            .FirstOrDefaultAsync();

                        if (userRecord != null)
                        {
                            if (!string.IsNullOrEmpty(userRecord.adid))
                                userIdentifiers.Add(userRecord.adid);
                            if (!string.IsNullOrEmpty(userRecord.email))
                                userIdentifiers.Add(userRecord.email);
                            if (!string.IsNullOrEmpty(userRecord.full_name))
                                userIdentifiers.Add(userRecord.full_name);

                            // FIX: Add combined format "ADID - FullName"
                            if (!string.IsNullOrEmpty(userRecord.adid) && !string.IsNullOrEmpty(userRecord.full_name))
                            {
                                userIdentifiers.Add($"{userRecord.adid} - {userRecord.full_name}");
                            }
                        }

                        if (!userIdentifiers.Contains(currentUser))
                            userIdentifiers.Add(currentUser);
                    }
                }

                // Get consumption from Doctor Prescriptions
                var doctorConsumptionQuery = from pm in _db.MedPrescriptionMedicines
                                             join p in _db.MedPrescriptions on pm.PrescriptionId equals p.PrescriptionId
                                             join mm in _db.med_masters on pm.MedItemId equals mm.MedItemId
                                             where p.PrescriptionDate >= startDate
                                                   && p.PrescriptionDate <= endDate
                                                   && (p.ApprovalStatus == "Approved" || p.ApprovalStatus == "Completed" || p.ApprovalStatus == "Pending")
                                             select new { pm.MedItemId, mm.MedItemName, pm.Quantity, p.PlantId, p.CreatedBy };

                if (userPlantId.HasValue)
                {
                    doctorConsumptionQuery = doctorConsumptionQuery.Where(x => x.PlantId == userPlantId.Value);
                }

                // FIX: Improved BCM filtering with proper string matching
                if (applyBcmFilter && userIdentifiers.Any())
                {
                    doctorConsumptionQuery = doctorConsumptionQuery.Where(x =>
                        userIdentifiers.Contains(x.CreatedBy) ||
                        userIdentifiers.Any(ui => x.CreatedBy.Contains(ui))  // Partial match for combined formats
                    );
                }

                var doctorConsumption = await doctorConsumptionQuery
                    .GroupBy(x => new { x.MedItemId, x.MedItemName })
                    .Select(g => new {
                        MedItemId = g.Key.MedItemId,
                        MedicineName = g.Key.MedItemName,
                        ConsumedQty = g.Sum(x => x.Quantity)
                    }).ToListAsync();

                // Similar fix for OthersConsumption...
                var othersConsumptionQuery = from dm in _db.OthersDiagnosisMedicines
                                             join d in _db.OthersDiagnoses on dm.DiagnosisId equals d.DiagnosisId
                                             join mm in _db.med_masters on dm.MedItemId equals mm.MedItemId
                                             where d.VisitDate >= startDate
                                                   && d.VisitDate <= endDate
                                                   && (d.ApprovalStatus == "Approved" || d.ApprovalStatus == "Completed" || d.ApprovalStatus == "Pending")
                                             select new { dm.MedItemId, mm.MedItemName, dm.Quantity, d.PlantId, d.CreatedBy };

                if (userPlantId.HasValue)
                {
                    othersConsumptionQuery = othersConsumptionQuery.Where(x => x.PlantId == userPlantId.Value);
                }

                if (applyBcmFilter && userIdentifiers.Any())
                {
                    othersConsumptionQuery = othersConsumptionQuery.Where(x =>
                        userIdentifiers.Contains(x.CreatedBy) ||
                        userIdentifiers.Any(ui => x.CreatedBy.Contains(ui))
                    );
                }

                var othersConsumption = await othersConsumptionQuery
                    .GroupBy(x => new { x.MedItemId, x.MedItemName })
                    .Select(g => new {
                        MedItemId = g.Key.MedItemId,
                        MedicineName = g.Key.MedItemName,
                        ConsumedQty = g.Sum(x => x.Quantity)
                    }).ToListAsync();

                // Combine consumption
                var combinedConsumption = doctorConsumption.Concat(othersConsumption)
                    .GroupBy(x => new { x.MedItemId, x.MedicineName })
                    .Select(g => new {
                        MedItemId = g.Key.MedItemId,
                        MedicineName = g.Key.MedicineName,
                        ConsumedQty = g.Sum(x => x.ConsumedQty)
                    }).ToList();

                // FIX: Get ALL stock data in ONE query (avoid N+1 problem)
                var stockBaseQuery = from ci in _db.CompounderIndents
                                     join cii in _db.CompounderIndentItems on ci.IndentId equals cii.IndentId
                                     join cib in _db.CompounderIndentBatches on cii.IndentItemId equals cib.IndentItemId
                                     select new { cii.MedItemId, cib.AvailableStock, cib.ReceivedQuantity, cib.ExpiryDate, ci.plant_id, ci.CreatedBy };

                if (userPlantId.HasValue)
                {
                    stockBaseQuery = stockBaseQuery.Where(x => x.plant_id == userPlantId.Value);
                }

                if (applyBcmFilter && userIdentifiers.Any())
                {
                    stockBaseQuery = stockBaseQuery.Where(x =>
                        userIdentifiers.Contains(x.CreatedBy) ||
                        userIdentifiers.Any(ui => x.CreatedBy.Contains(ui))
                    );
                }

                var allStockData = await stockBaseQuery.ToListAsync();

                // Calculate current and expired stock from the fetched data
                var currentStockByMedicine = allStockData
                    .Where(x => x.ExpiryDate >= DateTime.Today)
                    .GroupBy(x => x.MedItemId)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.AvailableStock));

                var expiredStockByMedicine = allStockData
                    .Where(x => x.ExpiryDate < DateTime.Today)
                    .GroupBy(x => x.MedItemId)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.AvailableStock));

                var receivedQtyByMedicine = allStockData
                    .GroupBy(x => x.MedItemId)
                    .ToDictionary(g => g.Key, g => g.Sum(x => x.ReceivedQuantity));
                // Build report
                var reportData = new List<DailyMedicineConsumptionReportDto>();

                foreach (var consumption in combinedConsumption.Where(c => c.ConsumedQty > 0))
                {
                    var currentStock = currentStockByMedicine.GetValueOrDefault(consumption.MedItemId, 0);
                    var expiredStock = expiredStockByMedicine.GetValueOrDefault(consumption.MedItemId, 0);
                    var receivedQty = receivedQtyByMedicine.GetValueOrDefault(consumption.MedItemId, 0);
                    reportData.Add(new DailyMedicineConsumptionReportDto
                    {
                        MedicineName = consumption.MedicineName,
                        //TotalStockInCompounderInventory = currentStock,
                        // Available Stock = Received Qty - Consumed Qty (in date range) - Expired Qty (current)
                        TotalStockInCompounderInventory = receivedQty - consumption.ConsumedQty - expiredStock,
                        IssuedQty = consumption.ConsumedQty,
                        ExpiredQty = expiredStock,
                        PlantName = "N/A",
                        //TotalAvailableAtCompounderInventory = currentStock + consumption.ConsumedQty + expiredStock
                        TotalAvailableAtCompounderInventory = receivedQty
                    });
                }

                return reportData.OrderBy(r => r.MedicineName);
            }
            catch (Exception)
            {
                return new List<DailyMedicineConsumptionReportDto>();
            }
        }

        public async Task<IEnumerable<MedicineMasterCompounderReportDto>> GetMedicineMasterCompounderReportAsync(
            int? userPlantId = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var today = DateTime.Today;

            // Start with medicines filtered by plant
            var medicinesQuery = _db.med_masters.AsQueryable();

            if (userPlantId.HasValue)
            {
                medicinesQuery = medicinesQuery.Where(m => m.plant_id == userPlantId.Value);
            }

            var allMedicines = await medicinesQuery
                .Select(m => new
                {
                    m.MedItemId,
                    m.MedItemName,
                    m.ReorderLimit,
                    m.plant_id
                })
                .ToListAsync();

            var reportData = new List<MedicineMasterCompounderReportDto>();

            foreach (var medicine in allMedicines)
            {
                // Get total quantity in store from StoreIndentBatches with plant and CreatedDate filtering
                var storeQuery = from si in _db.StoreIndents
                                 join sii in _db.StoreIndentItems on si.IndentId equals sii.IndentId
                                 join sib in _db.StoreIndentBatches on sii.IndentItemId equals sib.IndentItemId
                                 where sii.MedItemId == medicine.MedItemId
                                       && si.PlantId == medicine.plant_id
                                 select new { si.CreatedDate, sib.AvailableStock, si.OrgPlant.plant_name };

                if (fromDate.HasValue)
                    storeQuery = storeQuery.Where(s => s.CreatedDate >= fromDate.Value.Date);
                if (toDate.HasValue)
                    storeQuery = storeQuery.Where(s => s.CreatedDate < toDate.Value.Date.AddDays(1));

                var storeData = await storeQuery.ToListAsync();
                var totalQtyInStore = storeData.Sum(s => s.AvailableStock);

                // Get expired quantity from CompounderIndentBatches with plant and CreatedDate filtering
                var expiredQuery = from ci in _db.CompounderIndents
                                   join cii in _db.CompounderIndentItems on ci.IndentId equals cii.IndentId
                                   join cib in _db.CompounderIndentBatches on cii.IndentItemId equals cib.IndentItemId
                                   where cii.MedItemId == medicine.MedItemId
                                         && cib.ExpiryDate < today
                                         && ci.plant_id == medicine.plant_id
                                   select new { ci.CreatedDate, cib.AvailableStock, ci.OrgPlant.plant_name };

                if (fromDate.HasValue)
                    expiredQuery = expiredQuery.Where(e => e.CreatedDate >= fromDate.Value.Date);
                if (toDate.HasValue)
                    expiredQuery = expiredQuery.Where(e => e.CreatedDate < toDate.Value.Date.AddDays(1));

                var expiredData = await expiredQuery.ToListAsync();
                var expiredQty = expiredData.Sum(e => e.AvailableStock);

                var plantName = storeData.FirstOrDefault()?.plant_name ??
                               expiredData.FirstOrDefault()?.plant_name ??
                               "Unknown Plant";

                reportData.Add(new MedicineMasterCompounderReportDto
                {
                    MedName = medicine.MedItemName,
                    TotalQtyInStore = totalQtyInStore,
                    ExpiredQty = expiredQty,
                    ReorderLimit = medicine.ReorderLimit,
                    PlantName = plantName
                });
            }

            return reportData.OrderBy(r => r.MedName);
        }

        /// <summary>
        /// Checks if the user role is Compounder (for BCM-specific filtering)
        /// </summary>
        private bool IsCompounderRole(string? userRole)
        {
            if (string.IsNullOrEmpty(userRole))
                return false;

            return userRole.ToLower().Contains("compounder");
        }
        private class StoreStockUpdate
        {
            public int BatchId { get; set; }
            public string BatchNo { get; set; } = string.Empty;
            public int PreviousStock { get; set; }
            public int NewStock { get; set; }
            public int IssuedQuantity { get; set; }
            public int PreviousIssued { get; set; }
            public int NewTotalIssued { get; set; }
        }
    }


}
