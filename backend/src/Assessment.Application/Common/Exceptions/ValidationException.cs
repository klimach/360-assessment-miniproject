namespace Assessment.Application.Common.Exceptions
{
    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message)
        {
            Errors = new Dictionary<string, string[]>();
        }

        public ValidationException(string field, string message) : base(message)
        {
            Errors = new Dictionary<string, string[]> { [field] = [message] };
        }

        public ValidationException(IDictionary<string, string[]> errors, string message) : base(message)
        {
            Errors = new Dictionary<string, string[]>(errors);
        }

        public IReadOnlyDictionary<string, string[]> Errors { get; }
    }
}
