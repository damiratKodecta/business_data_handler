// IDatabaseService.cs
namespace business_data_handler.Interfaces;
public interface IDatabaseService
{
    Task PersistDataAsync(string data);
    Task<string?> GetBusinessDataAsync(string businessId);
}
