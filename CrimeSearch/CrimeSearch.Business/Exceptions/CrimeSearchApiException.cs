using System;
using System.Collections.Generic;
using System.Text;

namespace CrimeSearch.Business.Exceptions
{
    public class CrimeSearchApiException : Exception
    {
        public CrimeSearchApiException(string message, Exception? inner = null) : base(message, inner) { }

    }
}
