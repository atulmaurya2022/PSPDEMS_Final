using EMS.WebApp.Data;

namespace EMS.WebApp.Services
{
    public interface IAccountLoginRepository
    {
        Task<SysUser?> GetByAdidAsync(string adid);
        Task<SysUser?> GetByEmailAsync(string user_name);
        Task UpdateAsync(SysUser user);
        Task UpdateLastActivityAsync(string userName);

    }
}
