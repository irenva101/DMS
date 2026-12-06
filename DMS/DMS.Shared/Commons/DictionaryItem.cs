namespace DMS.Shared.Commons
{
    // One option of a dropdown
    public class DictionaryItem<T>
    {
        public string Name { get; set; }
        public T Value { get; set; }
    }
}
