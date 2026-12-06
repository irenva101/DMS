using DMS.Shared.Constants;

namespace DMS.Library.Helpers
{
    /// <summary>
    /// The one place that decides a contract's status. ContractRepository filters with the same dates.
    /// </summary>
    public static class ContractStatusRules
    {
        public const int ExpiringDays = 60;

        public static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow);

        public static ContractStatus GetStatus(DateOnly? expiryDate, DateOnly today)
        {
            if (expiryDate == null)
                return ContractStatus.OpenEnded;
            if (expiryDate < today)
                return ContractStatus.Expired;
            if (expiryDate <= today.AddDays(ExpiringDays))
                return ContractStatus.Expiring;

            return ContractStatus.Active;
        }
    }
}
