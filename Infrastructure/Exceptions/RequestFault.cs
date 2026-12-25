namespace MAS.Payments.Infrastructure.Exceptions
{
    using System;

    // An exception that means the request itself is wrong: the API answers it with its reason under a 4xx code
    // and does not write it to the log as an error. A null argument is left out on purpose: it is a broken
    // contract of the code and not something the user of the API could set right
    public static class RequestFault
    {
        public static bool Is(Exception exception)
        {
            return exception is EntityNotFoundException
                || exception is ArgumentException and not ArgumentNullException;
        }
    }
}
