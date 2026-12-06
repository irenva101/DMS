namespace DMS.Library.Services.Models.FormTemplate.DataOut
{
    public class QueryFormDataOut
    {
        // All forms matching the filters, not just this page
        public int Count { get; set; }
        public List<FormTemplateDataOut> Data { get; set; } = [];
    }
}
