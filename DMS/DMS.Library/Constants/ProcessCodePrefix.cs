using DMS.Shared.Constants;

namespace DMS.Library.Constants
{
    // Code prefixes of the process templates (process_types.code_prefix); also the prefix of each process code
    public static class ProcessCodePrefix
    {
        public const string BusinessTransaction = "TRX";
        public const string DistributionDomestic = "DIST-D";
        public const string DistributionForeign = "DIST-I";
        public const string BankDomestic = "BNK";
        public const string BankForeign = "BNK-I";
        public const string Bill = "MNC";

        public static string ForDistribution(CustomerType customerType) =>
            customerType == CustomerType.Foreign ? DistributionForeign : DistributionDomestic;

        public static string ForBank(CustomerType customerType) =>
            customerType == CustomerType.Foreign ? BankForeign : BankDomestic;
    }
}
