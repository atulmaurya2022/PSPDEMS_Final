using System.Threading.Tasks;

namespace EMS.WebApp.Services
{
    public interface IUserPlantService
    {
        Task<int?> GetUserPlantIdAsync(string? userName);
        Task<string?> GetUserPlantCodeAsync(string? userName);
    }
}
