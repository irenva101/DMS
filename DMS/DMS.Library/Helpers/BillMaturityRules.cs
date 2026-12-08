using DMS.Shared.Constants;

namespace DMS.Library.Helpers
{
    /// <summary>
    /// The one place that decides whether a bill is due.
    /// </summary>
    public static class BillMaturityRules
    {
        public const int DueSoonDays = 14;

        public static BillMaturityStatus GetStatus(DateOnly maturityDate, DateOnly today)
        {
            if (maturityDate < today)
                return BillMaturityStatus.Due;
            if (maturityDate <= today.AddDays(DueSoonDays))
                return BillMaturityStatus.DueSoon;

            return BillMaturityStatus.Active;
        }
    }
}
