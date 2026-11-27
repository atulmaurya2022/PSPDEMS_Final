using EMS.WebApp.Data;
using Microsoft.EntityFrameworkCore;

namespace EMS.WebApp.Services
{
    public class HrEmployeeRepository : IHrEmployeeRepository
    {
        private readonly ApplicationDbContext _db;
        private readonly IUserPlantService? _userPlantService;

        public HrEmployeeRepository(ApplicationDbContext db, IUserPlantService? userPlantService = null)
        {
            _db = db;
            _userPlantService = userPlantService;
        }

        public async Task<IEnumerable<HrEmployee>> ListWithBaseAsync(int? userPlantId = null)
        {
            var query = _db.HrEmployees.AsNoTracking().AsQueryable();

            // Plant-wise filtering - employees can only be viewed from user's plant
            if (userPlantId.HasValue)
            {
                query = query.Where(e => e.plant_id == userPlantId.Value);
            }

            return await query
                .Include(m => m.org_department)
                .Include(m => m.org_plant)
                .Include(m => m.org_employee_category)
                .OrderBy(e => e.emp_name)
                .ToListAsync();
        }

        public async Task<(IEnumerable<HrEmployee> Items, int TotalCount, int FilteredCount)> GetPagedWithBaseAsync(
            int? userPlantId = null,
            int skip = 0,
            int take = 10,
            string? searchTerm = null,
            string? sortColumn = null,
            string? sortDirection = "asc")
        {
            var query = _db.HrEmployees.AsNoTracking().AsQueryable();

            if (userPlantId.HasValue)
            {
                query = query.Where(e => e.plant_id == userPlantId.Value);
            }

            var totalCount = await query.CountAsync();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim().ToLower();
                query = query.Where(e => (e.emp_name != null && e.emp_name.ToLower().Contains(term))
                                      || (e.emp_id != null && e.emp_id.ToLower().Contains(term))
                                      || (e.org_department != null && e.org_department.dept_name.ToLower().Contains(term))
                                      || (e.org_plant != null && e.org_plant.plant_name.ToLower().Contains(term)));
            }

            var filteredCount = await query.CountAsync();

            query = (sortColumn?.ToLower(), sortDirection?.ToLower()) switch
            {
                ("emp_id", "desc") => query.OrderByDescending(e => e.emp_id),
                ("emp_id", _) => query.OrderBy(e => e.emp_id),
                ("emp_name", "desc") => query.OrderByDescending(e => e.emp_name),
                ("emp_name", _) => query.OrderBy(e => e.emp_name),
                ("emp_grade", "desc") => query.OrderByDescending(e => e.emp_Grade),
                ("emp_grade", _) => query.OrderBy(e => e.emp_Grade),
                ("dept_name", "desc") => query.OrderByDescending(e => e.org_department != null ? e.org_department.dept_name : ""),
                ("dept_name", _) => query.OrderBy(e => e.org_department != null ? e.org_department.dept_name : ""),
                _ => query.OrderBy(e => e.emp_name)
            };

            var items = await query
                .Include(m => m.org_department)
                .Include(m => m.org_plant)
                .Include(m => m.org_employee_category)
                .Skip(skip)
                .Take(take)
                .ToListAsync();

            return (items, totalCount, filteredCount);
        }

        public async Task<HrEmployee?> GetByIdWithBaseAsync(int id, int? userPlantId = null)
        {
            var query = _db.HrEmployees.AsNoTracking().AsQueryable();

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(e => e.plant_id == userPlantId.Value);
            }

            return await query
                .Include(e => e.org_department)
                .Include(e => e.org_plant)
                .Include(e => e.org_employee_category)
                .FirstOrDefaultAsync(e => e.emp_uid == id);
        }

        public async Task<IEnumerable<OrgDepartment>> GetDepartmentListAsync(int? userPlantId = null)
        {
            var query = _db.org_departments.AsNoTracking().AsQueryable();

            // Optionally filter departments by plant if there's a relationship
            // For now, returning all departments - modify if departments are plant-specific
            return await query.OrderBy(d => d.dept_name).ToListAsync();
        }

        public async Task<IEnumerable<OrgPlant>> GetPlantListAsync(int? userPlantId = null)
        {
            var query = _db.org_plants.AsNoTracking().AsQueryable();

            // Only show user's plant for assignment
            if (userPlantId.HasValue)
            {
                query = query.Where(p => p.plant_id == userPlantId.Value);
            }

            return await query.OrderBy(p => p.plant_name).ToListAsync();
        }

        public async Task<IEnumerable<OrgEmployeeCategory>> GetEmployeeCategoryListAsync(int? userPlantId = null)
        {
            var query = _db.org_employee_categories.AsNoTracking().AsQueryable();

            // Optionally filter categories by plant if there's a relationship
            // For now, returning all categories - modify if categories are plant-specific
            return await query.OrderBy(c => c.emp_category_name).ToListAsync();
        }

        public async Task<List<HrEmployee>> ListAsync(int? userPlantId = null)
        {
            var query = _db.HrEmployees.AsNoTracking().AsQueryable();

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(e => e.plant_id == userPlantId.Value);
            }

            return await query
                .OrderBy(e => e.emp_name)
                .ToListAsync();
        }

        public async Task<HrEmployee> GetByIdAsync(int id, int? userPlantId = null)
        {
            var query = _db.HrEmployees.AsNoTracking().AsQueryable();

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(e => e.plant_id == userPlantId.Value);
            }

            return await query.FirstOrDefaultAsync(e => e.emp_uid == id);
        }

        public async Task AddAsync(HrEmployee entity)
        {
            _db.Set<HrEmployee>().Add(entity);
            await _db.SaveChangesAsync();
        }

        public async Task UpdateAsync(HrEmployee entity, string modifiedBy, DateTime modifiedOn)
        {
            var existingEntity = await _db.Set<HrEmployee>().FindAsync(entity.emp_uid);

            if (existingEntity != null)
            {
                // Update only the fields that should be changed
                existingEntity.emp_id = entity.emp_id;
                existingEntity.emp_name = entity.emp_name;
                existingEntity.emp_DOB = entity.emp_DOB;
                existingEntity.emp_Gender = entity.emp_Gender;
                existingEntity.emp_Grade = entity.emp_Grade;
                existingEntity.dept_id = entity.dept_id;
                // Note: plant_id should generally not be updated after creation for security reasons
                // but we'll allow it for legitimate transfers
                existingEntity.plant_id = entity.plant_id;
                existingEntity.emp_category_id = entity.emp_category_id;
                existingEntity.emp_blood_Group = entity.emp_blood_Group;
                existingEntity.marital_status = entity.marital_status;

                // Update modification audit fields
                existingEntity.ModifiedBy = modifiedBy;
                existingEntity.ModifiedOn = modifiedOn;

                // Preserve creation audit fields (don't change them)

                await _db.SaveChangesAsync();
            }
            else
            {
                throw new InvalidOperationException($"HrEmployee with ID {entity.emp_uid} not found.");
            }
        }

        public async Task DeleteAsync(int id, int? userPlantId = null)
        {
            var query = _db.HrEmployees.AsQueryable();

            // Plant-wise filtering
            if (userPlantId.HasValue)
            {
                query = query.Where(e => e.plant_id == userPlantId.Value);
            }

            var entity = await query.FirstOrDefaultAsync(e => e.emp_uid == id);
            if (entity != null)
            {
                _db.HrEmployees.Remove(entity);
                await _db.SaveChangesAsync();
            }
        }

        // Updated duplicate check method with plant filtering
        public async Task<bool> IsEmployeeIdExistsAsync(string empId, int? excludeId = null, int? userPlantId = null)
        {
            if (string.IsNullOrWhiteSpace(empId)) return false;

            var query = _db.HrEmployees.Where(e => e.emp_id.ToLower() == empId.ToLower());

            // Plant-wise filtering - check uniqueness within the same plant
            if (userPlantId.HasValue)
            {
                query = query.Where(e => e.plant_id == userPlantId.Value);
            }

            if (excludeId.HasValue)
            {
                query = query.Where(e => e.emp_uid != excludeId.Value);
            }

            return await query.AnyAsync();
        }

        // NEW: Helper methods for plant-based operations
        public async Task<int?> GetUserPlantIdAsync(string userName)
        {
            if (_userPlantService != null)
                return await _userPlantService.GetUserPlantIdAsync(userName);

            var user = await _db.SysUsers
                .AsNoTracking()
                .FirstOrDefaultAsync(u => (u.adid == userName || u.email == userName || u.full_name == userName) && u.is_active);

            return user?.plant_id;
        }

        public async Task<bool> IsUserAuthorizedForEmployeeAsync(int empUid, int userPlantId)
        {
            return await _db.HrEmployees.AnyAsync(e => e.emp_uid == empUid && e.plant_id == userPlantId);
        }
    }
}