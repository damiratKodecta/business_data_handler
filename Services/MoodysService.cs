
using System.Text.Json;
using business_data_handler.Interfaces;

namespace business_data_handler.Services
{
    public class MoodysService : IMoodysService
    {
        public async Task<string> FetchDataAsync(int businessId)
        {
            // Implement actual Moody's API call here
            await Task.Delay(100); // Simulating API call delay
            return JsonSerializer.Serialize(new BusinessData(
                businessId,
                submission_id: "sample id",
                request_query: "sample query",
                request_type: "sample type",
                created_ts: DateTime.Now,
                refresh_ts: null,
                company_name: "Sample Moody's Data",
                company_owner: "Owner Inc.",
                company_address: "123 Main St, Anytown, USA",
                company_size: 500,
                company_vat: "VAT123456"));
        }
    }
}
