namespace Assessment.Application.Common.Exceptions
{
    public class UniqueConstraintViolationException(Exception innerException)
        : Exception("A unique constraint was violated.", innerException);
}
