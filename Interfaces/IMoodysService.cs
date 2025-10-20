namespace business_data_handler.Interfaces;
/// IMoodysService.cs

    public interface IMoodysService
    {
        Task<string> FetchDataAsync(int businessId);
    }